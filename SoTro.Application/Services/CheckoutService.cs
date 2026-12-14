using SoTro.Application.DTOs.Readings;
using SoTro.Application.DTOs.Rooms;
using SoTro.Application.Interfaces.Repositories;
using SoTro.Application.Interfaces.Services;
using SoTro.Domain.Entities;
using SoTro.Domain.Enums;
using SoTro.Domain.Exceptions;

namespace SoTro.Application.Services;

/// <summary>
/// Ghép các bước trả phòng từ service sẵn có trong một transaction. Tiền tính tròn tháng,
/// như mọi hóa đơn khác.
/// </summary>
public class CheckoutService(
    IRoomRepository rooms,
    IInvoiceRepository invoices,
    IRoomService roomService,
    IReadingService readingService,
    IInvoiceService invoiceService,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : ICheckoutService
{
    // Giờ Việt Nam là UTC+7.
    private DateOnly Today => DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime.AddHours(7));

    // Xem trước chạy đúng luồng thật rồi hoàn tác, nên số xem trước luôn khớp số lưu.
    public Task<CheckoutResultDto> PreviewAsync(Guid tenantId, CheckoutRequest request, CancellationToken ct) =>
        unitOfWork.InTransactionAsync(() => RunAsync(tenantId, request, ct), commit: false, ct);

    public Task<CheckoutResultDto> CheckoutAsync(Guid tenantId, CheckoutRequest request, CancellationToken ct) =>
        unitOfWork.InTransactionAsync(() => RunAsync(tenantId, request, ct), commit: true, ct);

    // ---- Luồng trả phòng ----

    private async Task<CheckoutResultDto> RunAsync(Guid tenantId, CheckoutRequest request, CancellationToken ct)
    {
        var lease = await rooms.GetActiveLeaseByTenantAsync(tenantId, ct)
            ?? throw new AppException(ErrorKind.NotFound, "tenancy_not_found", "Không tìm thấy khách đang thuê.");
        var room = await rooms.GetByIdAsync(lease.RoomId, ct)
            ?? throw new AppException(ErrorKind.NotFound, "room_not_found", "Không tìm thấy phòng.");

        // Kết thúc đợt thuê trước: kiểm tra ngày và tiền cọc nằm ở đây.
        await roomService.CheckoutAsync(tenantId, request, ct);

        var month = new DateOnly(request.EndDate!.Value.Year, request.EndDate.Value.Month, 1);
        var issued = await invoices.ListIssuedInvoicesAsync(room.PropertyId, ct);
        if (issued.Any(item => item.LeaseId == lease.Id && item.Period > month))
            throw new AppException(ErrorKind.Conflict, "invoice_after_end",
                "Đã phát hành hóa đơn cho tháng sau ngày trả phòng. Hủy hóa đơn đó trước.");

        var (invoiceId, alreadyIssued) = request.SkipInvoice
            ? (null, false)
            : await FinalInvoiceAsync(room, lease, month, request.Readings, ct);

        var owing = await DeductAsync(room.PropertyId, lease, request, ct);

        return new CheckoutResultDto(
            invoiceId is { } id ? await invoiceService.GetAsync(id, ct) : null,
            alreadyIssued,
            owing,
            lease.DepositAmount,
            request.DepositDeducted,
            request.DepositRefund,
            lease.DepositAmount - request.DepositDeducted - request.DepositRefund,
            await MissingMonthAsync(room, lease, month, ct));
    }

    // Hóa đơn của tháng trả phòng: dùng cái đã phát hành, nếu chưa thì chốt số, tạo và phát hành.
    private async Task<(Guid? Id, bool AlreadyIssued)> FinalInvoiceAsync(
        Room room, Lease lease, DateOnly month, List<ReadingInput> readings, CancellationToken ct)
    {
        var current = (await invoices.ListAsync(room.PropertyId, month, ct))
            .FirstOrDefault(item => item.RoomId == room.Id && item.Status != InvoiceStatus.Void);
        if (current?.Status == InvoiceStatus.Issued)
        {
            if (current.LeaseId != lease.Id)
                throw new AppException(ErrorKind.Conflict, "room_already_billed",
                    "Phòng đã có hóa đơn tháng này của người thuê trước. Chọn không lập hóa đơn cuối.");
            return (current.Id, true);
        }

        if (readings.Count > 0)
        {
            foreach (var reading in readings) reading.RoomId = room.Id;
            await readingService.SaveAsync(
                room.PropertyId, new SaveReadingsRequest { Period = month, Readings = readings }, ct);
        }

        var id = await invoiceService.GenerateForRoomAsync(room.PropertyId, room.Id, month, ct)
            ?? throw new AppException(ErrorKind.Validation, "final_invoice_unavailable",
                "Chưa đủ số điện nước để tính hóa đơn cuối.");
        await invoiceService.IssueAsync(id, ct);
        return (id, false);
    }

    // Trừ cọc vào các hóa đơn còn thiếu, cũ trước. Trả về tổng nợ trước khi trừ.
    private async Task<long> DeductAsync(
        Guid propertyId, Lease lease, CheckoutRequest request, CancellationToken ct)
    {
        var open = (await invoices.ListIssuedInvoicesAsync(propertyId, ct))
            .Where(item => item.LeaseId == lease.Id && item.CarriedToInvoiceId == null && item.Remaining > 0)
            .OrderBy(item => item.Period)
            .ToList();
        var owing = open.Sum(item => item.Remaining);

        var left = request.DepositDeducted;
        if (left > owing)
            throw new AppException(ErrorKind.Validation, "deduct_exceeds_debt",
                "Tiền trừ cọc lớn hơn số khách còn nợ.");

        var paidOn = request.EndDate!.Value < Today ? request.EndDate.Value : Today;
        foreach (var invoice in open)
        {
            if (left == 0) break;
            var amount = Math.Min(left, invoice.Remaining);
            left -= amount;
            invoices.AddPayment(new Payment
            {
                OwnerId = invoice.OwnerId,
                InvoiceId = invoice.Id,
                Amount = amount,
                Method = PaymentMethod.Deposit,
                PaidOn = paidOn,
                Note = "Trừ cọc khi trả phòng",
            });
        }

        await unitOfWork.SaveChangesAsync(ct);
        return owing;
    }

    // Nhắc khi tháng liền trước chưa từng lập hóa đơn, vì trả phòng chỉ tính tháng cuối.
    private async Task<string?> MissingMonthAsync(Room room, Lease lease, DateOnly month, CancellationToken ct)
    {
        var previous = month.AddMonths(-1);
        if (lease.StartDate >= month) return null;
        var billed = (await invoices.ListAsync(room.PropertyId, previous, ct))
            .Any(item => item.RoomId == room.Id && item.Status != InvoiceStatus.Void);
        return billed ? null : $"Tháng {previous:MM/yyyy} chưa lập hóa đơn cho phòng này.";
    }
}
