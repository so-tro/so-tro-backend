using SoTro.Application.DTOs.Invoices;
using SoTro.Application.Interfaces.Repositories;
using SoTro.Application.Interfaces.Services;
using SoTro.Domain.Billing;
using SoTro.Domain.Entities;
using SoTro.Domain.Enums;
using SoTro.Domain.Exceptions;

namespace SoTro.Application.Services;

/// <summary>Thu tiền và công nợ. Lần thu không sửa, xóa được nên không dùng CrudService.</summary>
public class PaymentService(
    IInvoiceRepository invoices,
    IPropertyRepository properties,
    IInvoiceService invoiceService,
    IBankFeedRepository bankFeed,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : IPaymentService
{
    // Giờ Việt Nam là UTC+7.
    private DateOnly Today => DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime.AddHours(7));

    // ---- Thu tiền ----

    public async Task<InvoiceDto> AddAsync(Guid invoiceId, PaymentRequest request, CancellationToken ct)
    {
        var invoice = await FindPayableAsync(invoiceId, ct);
        var paidOn = request.PaidOn!.Value;
        if (request.Amount <= 0)
            throw new AppException(ErrorKind.Validation, "amount_required", "Số tiền phải lớn hơn 0.");
        // Trừ cọc chỉ ghi qua luồng trả phòng, để khớp với tiền cọc của đợt thuê.
        if (request.Method == PaymentMethod.Deposit)
            throw new AppException(ErrorKind.Validation, "method_not_allowed", "Chỉ trừ cọc được khi trả phòng.");
        if (paidOn > Today)
            throw new AppException(ErrorKind.Validation, "paid_on_future", "Ngày thu không được ở tương lai.");

        invoices.AddPayment(new Payment
        {
            OwnerId = invoice.OwnerId,
            InvoiceId = invoice.Id,
            Amount = request.Amount,
            Method = request.Method,
            PaidOn = paidOn,
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
        });
        await unitOfWork.SaveChangesAsync(ct);
        return await invoiceService.GetAsync(invoiceId, ct);
    }

    public async Task<InvoiceDto> VoidAsync(
        Guid invoiceId, Guid paymentId, VoidRequest request, CancellationToken ct)
    {
        var invoice = await FindPayableAsync(invoiceId, ct);
        var payment = invoice.Payments.FirstOrDefault(item => item.Id == paymentId)
            ?? throw new AppException(ErrorKind.NotFound, "payment_not_found", "Không tìm thấy lần thu.");
        if (payment.VoidedAt is not null)
            throw new AppException(ErrorKind.Conflict, "payment_voided", "Lần thu này đã hủy rồi.");

        payment.VoidedAt = clock.GetUtcNow();
        payment.VoidReason = request.Reason.Trim();

        // Lần thu tự động bị hủy thì giao dịch quay về chờ, để gán lại cho đúng hóa đơn.
        if (payment.BankTransactionId is { } transactionId
            && await bankFeed.GetTransactionAsync(transactionId, ct) is { } transaction)
        {
            transaction.Status = BankTransactionStatus.Pending;
            transaction.Reason = BankTransactionReason.Manual;
            transaction.InvoiceId = null;
        }
        await unitOfWork.SaveChangesAsync(ct);
        return await invoiceService.GetAsync(invoiceId, ct);
    }

    // ---- Công nợ ----

    // Gộp theo đợt thuê: một người còn nợ chỉ hiện một dòng.
    public async Task<DebtListDto> ListDebtsAsync(Guid propertyId, CancellationToken ct)
    {
        _ = await properties.GetByIdAsync(propertyId, ct)
            ?? throw new AppException(ErrorKind.NotFound, "property_not_found", "Không tìm thấy nhà trọ.");

        var issued = await invoices.ListIssuedInvoicesAsync(propertyId, ct);
        var today = Today;

        var debts = issued
            .Where(invoice => invoice.CarriedToInvoiceId is null && invoice.Remaining != 0)
            .GroupBy(invoice => (invoice.RoomId, invoice.LeaseId))
            .Select(group =>
            {
                var owing = group.Where(item => item.Remaining > 0).OrderBy(item => item.Period).ToList();
                var amount = group.Sum(item => item.Remaining);
                if (owing.Count == 0 || amount <= 0) return null;

                var since = owing.Min(item => Debts.OldestDue(item, issued));
                return new DebtDto(
                    owing[0].Id, owing[^1].RoomCode, owing[^1].TenantName, amount, owing[^1].Period, since,
                    Math.Max(0, today.DayNumber - since.DayNumber));
            })
            .OfType<DebtDto>()
            .OrderByDescending(debt => debt.Amount)
            .ThenBy(debt => debt.RoomCode)
            .ToList();

        return new DebtListDto(debts.Sum(debt => debt.Amount), debts);
    }

    // ---- Hỗ trợ ----

    // Chỉ thu (hoặc hủy thu) trên hóa đơn đã phát hành và chưa chuyển nợ đi.
    private async Task<Invoice> FindPayableAsync(Guid id, CancellationToken ct)
    {
        var invoice = await invoices.GetByIdAsync(id, ct)
            ?? throw new AppException(ErrorKind.NotFound, "invoice_not_found", "Không tìm thấy hóa đơn.");
        if (invoice.Status != InvoiceStatus.Issued)
            throw new AppException(ErrorKind.Conflict, "invoice_not_payable",
                "Chỉ thu tiền trên hóa đơn đã phát hành.");
        if (invoice.CarriedToInvoiceId is not null)
            throw new AppException(ErrorKind.Conflict, "invoice_carried",
                "Số còn lại đã chuyển sang hóa đơn kỳ sau, hãy thu ở hóa đơn đó.");
        return invoice;
    }
}
