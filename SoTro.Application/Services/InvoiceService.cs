using System.Globalization;
using System.Security.Cryptography;
using SoTro.Application.DTOs.Invoices;
using SoTro.Application.DTOs.Readings;
using SoTro.Application.Interfaces.Repositories;
using SoTro.Application.Interfaces.Services;
using SoTro.Domain.Billing;
using SoTro.Domain.Entities;
using SoTro.Domain.Enums;
using SoTro.Domain.Exceptions;

namespace SoTro.Application.Services;

/// <summary>Hóa đơn. Số liệu lấy từ bảng chốt số và có vòng đời riêng, nên không dùng CrudService.</summary>
public class InvoiceService(
    IInvoiceRepository invoices,
    IReadingService readings,
    IPropertyRepository properties,
    IBankAccountRepository accounts,
    IPricingRepository pricing,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : IInvoiceService
{
    // Bỏ các ký tự dễ đọc nhầm: 0, O, 1, I.
    private const string CodeAlphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";

    // Giờ Việt Nam là UTC+7.
    private DateOnly Today => DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime.AddHours(7));

    // ---- Theo kỳ ----

    public async Task<InvoiceListDto> ListAsync(Guid propertyId, DateOnly period, CancellationToken ct)
    {
        var property = await FindPropertyAsync(propertyId, ct);
        var month = FirstDay(period);
        var sheet = await readings.GetSheetAsync(propertyId, month, ct);
        var list = await invoices.ListAsync(propertyId, month, ct);
        return await ToListAsync(property, sheet, list, ct);
    }

    public async Task<InvoiceListDto> GenerateAsync(Guid propertyId, DateOnly period, CancellationToken ct)
    {
        var (property, sheet, list) = await GenerateCoreAsync(propertyId, period, null, ct);
        return await ToListAsync(property, sheet, list, ct);
    }

    public async Task<Guid?> GenerateForRoomAsync(
        Guid propertyId, Guid roomId, DateOnly period, CancellationToken ct)
    {
        var (_, sheet, list) = await GenerateCoreAsync(propertyId, period, roomId, ct);
        if (!sheet.Rooms.Any(row => row.RoomId == roomId && row.Bill is not null)) return null;
        return list.First(item => item.RoomId == roomId && item.Status != InvoiceStatus.Void).Id;
    }

    // Nháp đã có được tính lại, giữ nguyên các khoản thêm tay. roomId null là cả nhà.
    private async Task<(Property, ReadingSheetDto, List<Invoice>)> GenerateCoreAsync(
        Guid propertyId, DateOnly period, Guid? roomId, CancellationToken ct)
    {
        var property = await FindPropertyAsync(propertyId, ct);
        var month = FirstDay(period);
        var sheet = await readings.GetSheetAsync(propertyId, month, ct);
        if (sheet.BillingNotice is { } notice) throw Invalid("billing_unavailable", notice);

        var config = (await pricing.GetEffectiveAsync(propertyId, month, ct))!;
        var list = await invoices.ListAsync(propertyId, month, ct);
        var issued = await invoices.ListIssuedInvoicesAsync(propertyId, ct);

        foreach (var row in sheet.Rooms.Where(row => row.Bill is not null && (roomId == null || row.RoomId == roomId)))
        {
            var active = list.FirstOrDefault(item => item.RoomId == row.RoomId && item.Status != InvoiceStatus.Void);
            if (active is null)
            {
                var invoice = NewDraft(property, month, row, config.RoundToThousand, issued);
                invoices.Add(invoice);
                list.Add(invoice);
            }
            else if (active.Status == InvoiceStatus.Draft)
            {
                Refresh(active, row, config.RoundToThousand, issued);
            }
        }

        await unitOfWork.SaveChangesAsync(ct);
        return (property, sheet, list);
    }

    public async Task<InvoiceListDto> IssueAllAsync(Guid propertyId, DateOnly period, CancellationToken ct)
    {
        var property = await FindPropertyAsync(propertyId, ct);
        var month = FirstDay(period);
        var sheet = await readings.GetSheetAsync(propertyId, month, ct);
        var list = await invoices.ListAsync(propertyId, month, ct);

        var drafts = list.Where(item => item.Status == InvoiceStatus.Draft).ToList();
        if (drafts.Count == 0) throw Invalid("no_draft", "Không có hóa đơn nháp để phát hành.");

        await IssueCoreAsync(property, sheet, drafts, ct);
        return await ToListAsync(property, sheet, list, ct);
    }

    // ---- Một hóa đơn ----

    public async Task<InvoiceDto> GetAsync(Guid id, CancellationToken ct) =>
        await ToDtoAsync(await FindAsync(id, ct), ct);

    public async Task<InvoiceDto> IssueAsync(Guid id, CancellationToken ct)
    {
        var invoice = await FindDraftAsync(id, ct);
        var property = await FindPropertyAsync(invoice.PropertyId, ct);
        var sheet = await readings.GetSheetAsync(invoice.PropertyId, invoice.Period, ct);
        await IssueCoreAsync(property, sheet, [invoice], ct);
        return await ToDtoAsync(invoice, ct);
    }

    public async Task<InvoiceDto> VoidAsync(Guid id, VoidRequest request, CancellationToken ct)
    {
        var invoice = await FindAsync(id, ct);
        if (invoice.Status != InvoiceStatus.Issued)
            throw Conflict("invoice_not_issued", "Chỉ hủy được hóa đơn đã phát hành.");
        if (invoice.CarriedToInvoiceId is not null)
            throw Conflict("invoice_carried", "Số còn lại đã chuyển sang hóa đơn kỳ sau. Hủy hóa đơn đó trước.");
        if (invoice.PaidAmount > 0)
            throw Conflict("invoice_has_payments", "Hóa đơn đã thu tiền. Hủy các lần thu trước.");

        // Trả nợ cũ về lại các hóa đơn đã dồn vào đây.
        var issued = await invoices.ListIssuedInvoicesAsync(invoice.PropertyId, ct);
        foreach (var source in issued.Where(item => item.CarriedToInvoiceId == invoice.Id))
            source.CarriedToInvoiceId = null;

        invoice.Status = InvoiceStatus.Void;
        invoice.VoidReason = request.Reason.Trim();
        await unitOfWork.SaveChangesAsync(ct);
        return await ToDtoAsync(invoice, ct);
    }

    public async Task<InvoiceDto> AddAdjustmentAsync(Guid id, AdjustmentRequest request, CancellationToken ct)
    {
        var invoice = await FindDraftAsync(id, ct);
        if (request.Amount == 0) throw Invalid("amount_required", "Nhập số tiền khác 0.");

        invoices.AddLine(new InvoiceLine
        {
            OwnerId = invoice.OwnerId,
            InvoiceId = invoice.Id,
            LineNo = invoice.Lines.Select(line => line.LineNo).DefaultIfEmpty().Max() + 1,
            Kind = BillLineKind.Adjustment,
            Name = request.Name.Trim(),
            Quantity = 1,
            Unit = "lần",
            Amount = request.Amount,
        });
        invoice.UpdateTotal();
        if (invoice.Charges < 0) throw Invalid("total_negative", "Giảm trừ lớn hơn số tiền của hóa đơn.");

        await unitOfWork.SaveChangesAsync(ct);
        return await ToDtoAsync(invoice, ct);
    }

    public async Task<InvoiceDto> RemoveAdjustmentAsync(Guid id, Guid lineId, CancellationToken ct)
    {
        var invoice = await FindDraftAsync(id, ct);
        var line = invoice.Lines.FirstOrDefault(item => item.Id == lineId && item.Kind == BillLineKind.Adjustment)
            ?? throw new AppException(ErrorKind.NotFound, "adjustment_not_found", "Không tìm thấy khoản thêm tay.");

        invoices.RemoveLine(invoice, line);
        invoice.UpdateTotal();
        await unitOfWork.SaveChangesAsync(ct);
        return await ToDtoAsync(invoice, ct);
    }

    // Hóa đơn đã phát hành không xóa, chỉ hủy.
    public async Task DeleteDraftAsync(Guid id, CancellationToken ct)
    {
        invoices.Remove(await FindDraftAsync(id, ct));
        await unitOfWork.SaveChangesAsync(ct);
    }

    // ---- Người thuê xem ----

    public async Task<PublicInvoiceDto> GetPublicAsync(string token, CancellationToken ct)
    {
        var invoice = await invoices.GetByTokenAsync(token, ct) ?? throw NotFound();
        return new PublicInvoiceDto(
            invoice.Period, invoice.Status, invoice.PropertyName!, invoice.RoomCode, invoice.TenantName,
            invoice.Code!, invoice.DueDate!.Value, invoice.Total, Payment(invoice), Lines(invoice),
            invoice.PaidAmount, invoice.Remaining, await CarriedPeriodAsync(invoice, ct));
    }

    // ---- Phát hành ----

    // Khóa nội dung, chụp lại tên nhà và tài khoản, cấp mã và link, nhận nợ cũ.
    private async Task IssueCoreAsync(
        Property property, ReadingSheetDto sheet, IReadOnlyList<Invoice> drafts, CancellationToken ct)
    {
        var issued = await invoices.ListIssuedInvoicesAsync(property.Id, ct);
        var outdated = drafts.Where(draft => IsOutdated(draft, sheet, issued))
            .Select(draft => draft.RoomCode)
            .ToList();
        if (outdated.Count > 0)
            throw Conflict("draft_outdated",
                $"Số liệu phòng {string.Join(", ", outdated)} đã thay đổi. Bấm cập nhật nháp rồi xem lại.");

        var account = property.BankAccountId is { } accountId ? await accounts.GetByIdAsync(accountId, ct) : null;
        var config = (await pricing.GetEffectiveAsync(property.Id, sheet.Period, ct))!;
        var today = Today;
        var used = new HashSet<string>();

        foreach (var invoice in drafts)
        {
            string code;
            do code = NewCode(invoice);
            while (!used.Add(code) || await invoices.CodeExistsAsync(code, ct));

            foreach (var source in Debts.Sources(issued, invoice.LeaseId, invoice.Period))
                source.CarriedToInvoiceId = invoice.Id;

            invoice.Status = InvoiceStatus.Issued;
            invoice.Code = code;
            invoice.PublicToken = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));
            invoice.IssuedAt = clock.GetUtcNow();
            invoice.DueDate = DueDate(invoice.Period, config.InvoiceDueDay, today);
            invoice.PropertyName = property.Name;
            invoice.BankBin = account?.BankBin;
            invoice.BankName = account?.BankName;
            invoice.AccountNumber = account?.AccountNumber;
            invoice.AccountName = account?.AccountName;
        }

        await unitOfWork.SaveChangesAsync(ct);
    }

    // Hạn là ngày đã cấu hình của tháng sau kỳ; phát hành trễ hơn thì hạn là hôm phát hành.
    private static DateOnly DueDate(DateOnly period, int day, DateOnly today)
    {
        var due = period.AddMonths(1).AddDays(day - 1);
        return due < today ? today : due;
    }

    // Ví dụ NT1226P101K7QM: tháng năm, số phòng, 4 ký tự ngẫu nhiên để không trùng giữa các chủ trọ.
    private static string NewCode(Invoice invoice)
    {
        var room = new string(invoice.RoomCode.Where(char.IsAsciiLetterOrDigit).Take(6).ToArray()).ToUpperInvariant();
        var suffix = RandomNumberGenerator.GetString(CodeAlphabet, 4);
        return $"NT{invoice.Period.ToString("MMyy", CultureInfo.InvariantCulture)}P{room}{suffix}";
    }

    // ---- Dòng tiền ----

    // Các dòng hệ thống tự tính: tiền kỳ này từ số liệu hiện tại, rồi nợ cũ nếu có.
    private static List<InvoiceLine> AutoLines(ReadingRowDto row, DateOnly period, IReadOnlyList<Invoice> issued)
    {
        var lines = ChargeLines(row);
        if (Debts.CarryLine(Debts.Sources(issued, row.LeaseId, period)) is { } carry) lines.Add(carry);
        return lines;
    }

    private static List<InvoiceLine> ChargeLines(ReadingRowDto row) => row.Bill!.Lines.Select(line => new InvoiceLine
    {
        Kind = line.Kind,
        Name = line.Name,
        Quantity = line.Quantity,
        Unit = line.Unit,
        UnitPrice = line.UnitPrice,
        Amount = line.Amount,
        Note = line switch
        {
            { Kind: BillLineKind.Electricity, Unit: "kWh" } => MeterNote(row.Electricity),
            { Kind: BillLineKind.Water, Unit: "m³" } => MeterNote(row.Water),
            _ => null,
        },
    }).ToList();

    private static string MeterNote(MeterDto meter) =>
        $"Số cũ {meter.PreviousValue:0.#} · số mới {meter.CurrentValue:0.#}"
        + (meter.OldMeterFinal is null ? "" : " · đã thay đồng hồ");

    private static Invoice NewDraft(
        Property property, DateOnly month, ReadingRowDto row, bool roundToThousand, IReadOnlyList<Invoice> issued)
    {
        var invoice = new Invoice
        {
            Id = Guid.NewGuid(),
            OwnerId = property.OwnerId,
            PropertyId = property.Id,
            RoomId = row.RoomId,
            Period = month,
        };
        Fill(invoice, row, roundToThousand);

        var number = 0;
        foreach (var line in AutoLines(row, month, issued))
        {
            Attach(line, invoice, ++number);
            invoice.Lines.Add(line);
        }
        invoice.UpdateTotal();
        return invoice;
    }

    // Thay các dòng tự tính, đánh số lại để khoản thêm tay nằm cuối.
    private void Refresh(Invoice invoice, ReadingRowDto row, bool roundToThousand, IReadOnlyList<Invoice> issued)
    {
        Fill(invoice, row, roundToThousand);
        foreach (var line in invoice.Lines.Where(line => line.Kind != BillLineKind.Adjustment).ToList())
            invoices.RemoveLine(invoice, line);

        var manual = invoice.Lines.OrderBy(line => line.LineNo).ToList();
        var number = 0;
        foreach (var line in AutoLines(row, invoice.Period, issued))
        {
            Attach(line, invoice, ++number);
            invoices.AddLine(line);
        }
        foreach (var line in manual) line.LineNo = ++number;
        invoice.UpdateTotal();
    }

    private static void Fill(Invoice invoice, ReadingRowDto row, bool roundToThousand)
    {
        invoice.LeaseId = row.LeaseId;
        invoice.RoomCode = row.RoomCode;
        invoice.TenantName = row.TenantName ?? "";
        invoice.RoundToThousand = roundToThousand;
    }

    private static void Attach(InvoiceLine line, Invoice invoice, int number)
    {
        line.OwnerId = invoice.OwnerId;
        line.InvoiceId = invoice.Id;
        line.LineNo = number;
    }

    // Nháp lệch khi các dòng tự tính khác với tính lại từ số liệu và công nợ hiện tại.
    private static bool IsOutdated(Invoice invoice, ReadingSheetDto sheet, IReadOnlyList<Invoice> issued)
    {
        if (invoice.Status != InvoiceStatus.Draft) return false;
        var row = sheet.Rooms.FirstOrDefault(item => item.RoomId == invoice.RoomId);
        if (row?.Bill is null || row.LeaseId != invoice.LeaseId || (row.TenantName ?? "") != invoice.TenantName)
            return true;

        static (BillLineKind, string, decimal, long?, long, string?) Key(InvoiceLine line) =>
            (line.Kind, line.Name, line.Quantity, line.UnitPrice, line.Amount, line.Note);

        var saved = invoice.Lines.Where(line => line.Kind != BillLineKind.Adjustment).OrderBy(line => line.LineNo);
        return !saved.Select(Key).SequenceEqual(AutoLines(row, invoice.Period, issued).Select(Key));
    }

    // ---- Đổi sang DTO ----

    private async Task<InvoiceListDto> ToListAsync(
        Property property, ReadingSheetDto sheet, List<Invoice> list, CancellationToken ct)
    {
        var config = await pricing.GetEffectiveAsync(property.Id, sheet.Period, ct);
        var today = Today;
        var billed = list.Where(item => item.Status != InvoiceStatus.Void).Select(item => item.RoomId).ToHashSet();
        var issued = await invoices.ListIssuedInvoicesAsync(property.Id, ct);

        var items = list
            .OrderBy(item => item.Status == InvoiceStatus.Void)
            .ThenBy(item => item.RoomCode.Length).ThenBy(item => item.RoomCode)
            .Select(item => new InvoiceSummaryDto(
                item.Id, item.RoomCode, item.TenantName, item.Status, item.Total, item.Code, item.DueDate,
                IsOverdue(item, today), IsOutdated(item, sheet, issued), item.PaidAmount, item.Remaining,
                item.CarriedToInvoiceId is not null))
            .ToList();

        return new InvoiceListDto(
            sheet.Period,
            sheet.Rooms.Count(row => row.Bill is not null && !billed.Contains(row.RoomId)),
            sheet.Rooms.Count(row => row.Bill is null && !billed.Contains(row.RoomId)),
            sheet.BillingNotice,
            config is null ? null : DueDate(sheet.Period, config.InvoiceDueDay, today),
            property.BankAccountId is not null,
            items);
    }

    private async Task<InvoiceDto> ToDtoAsync(Invoice invoice, CancellationToken ct)
    {
        var outdated = invoice.Status == InvoiceStatus.Draft
            && IsOutdated(invoice, await readings.GetSheetAsync(invoice.PropertyId, invoice.Period, ct),
                await invoices.ListIssuedInvoicesAsync(invoice.PropertyId, ct));

        return new InvoiceDto(
            invoice.Id, invoice.Period, invoice.Status, invoice.RoomCode, invoice.TenantName, invoice.PropertyName,
            invoice.Total, invoice.Code, invoice.PublicToken, invoice.DueDate, IsOverdue(invoice, Today), outdated,
            invoice.VoidReason, Payment(invoice), Lines(invoice),
            invoice.PaidAmount, invoice.Remaining, invoice.CarriedToInvoiceId, await CarriedPeriodAsync(invoice, ct),
            invoice.Payments.OrderBy(payment => payment.PaidOn).ThenBy(payment => payment.CreatedAt)
                .Select(payment => new PaymentDto(payment.Id, payment.Amount, payment.Method, payment.PaidOn,
                    payment.Note, payment.VoidedAt is not null, payment.VoidReason))
                .ToList());
    }

    private async Task<DateOnly?> CarriedPeriodAsync(Invoice invoice, CancellationToken ct) =>
        invoice.CarriedToInvoiceId is { } id ? await invoices.GetPeriodAsync(id, ct) : null;

    // QR mang số còn lại; không có khi đã trả đủ, đã chuyển nợ sang kỳ sau hoặc chưa chọn tài khoản.
    private static PaymentInfoDto? Payment(Invoice invoice) =>
        invoice is
        {
            Status: InvoiceStatus.Issued, CarriedToInvoiceId: null,
            BankBin: { } bin, AccountNumber: { } number, Remaining: > 0,
        }
            ? new PaymentInfoDto(invoice.BankName!, number, invoice.AccountName!, invoice.Code!,
                VietQr.ImageUrl(bin, number, invoice.Remaining, invoice.Code!, invoice.AccountName!))
            : null;

    private static List<InvoiceLineDto> Lines(Invoice invoice) => invoice.Lines
        .OrderBy(line => line.LineNo)
        .Select(line => new InvoiceLineDto(line.Id, line.Kind, line.Name, line.Quantity, line.Unit, line.UnitPrice,
            line.Amount, line.Note))
        .ToList();

    private static bool IsOverdue(Invoice invoice, DateOnly today) =>
        invoice is { Status: InvoiceStatus.Issued, CarriedToInvoiceId: null, Remaining: > 0 }
        && invoice.DueDate < today;

    // ---- Hỗ trợ ----

    private async Task<Invoice> FindAsync(Guid id, CancellationToken ct) =>
        await invoices.GetByIdAsync(id, ct) ?? throw NotFound();

    private async Task<Invoice> FindDraftAsync(Guid id, CancellationToken ct)
    {
        var invoice = await FindAsync(id, ct);
        return invoice.Status == InvoiceStatus.Draft
            ? invoice
            : throw Conflict("invoice_locked", "Hóa đơn đã phát hành hoặc đã hủy nên không sửa được.");
    }

    private async Task<Property> FindPropertyAsync(Guid id, CancellationToken ct) =>
        await properties.GetByIdAsync(id, ct)
            ?? throw new AppException(ErrorKind.NotFound, "property_not_found", "Không tìm thấy nhà trọ.");

    private static DateOnly FirstDay(DateOnly date) => new(date.Year, date.Month, 1);

    private static AppException NotFound() => new(ErrorKind.NotFound, "invoice_not_found", "Không tìm thấy hóa đơn.");

    private static AppException Invalid(string code, string message) => new(ErrorKind.Validation, code, message);

    private static AppException Conflict(string code, string message) => new(ErrorKind.Conflict, code, message);
}
