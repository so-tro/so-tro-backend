using SoTro.Application.DTOs.Reminders;
using SoTro.Application.Interfaces.Repositories;
using SoTro.Application.Interfaces.Services;
using SoTro.Domain.Entities;
using SoTro.Domain.Enums;
using SoTro.Domain.Exceptions;

namespace SoTro.Application.Services;

/// <summary>Danh sách phòng cần nhắc nợ và lịch sử nhắc. Việc gửi tin do chủ trọ làm bằng Zalo hoặc SMS của họ.</summary>
public class ReminderService(
    IPaymentService payments,
    IInvoiceRepository invoices,
    IReminderRepository reminders,
    IUnitOfWork unitOfWork) : IReminderService
{
    // ---- Danh sách ----

    // Dựa trên công nợ nên chỉ có phòng còn nợ, đã thanh toán là biến mất khỏi danh sách.
    public async Task<ReminderListDto> ListAsync(Guid propertyId, CancellationToken ct)
    {
        var debts = await payments.ListDebtsAsync(propertyId, ct);
        if (debts.Debts.Count == 0) return new ReminderListDto(0, []);

        var ids = debts.Debts.Select(debt => debt.InvoiceId).ToList();
        var byId = (await invoices.ListByIdsAsync(ids, ct)).ToDictionary(invoice => invoice.Id);
        var phones = await reminders.ListPhonesAsync(
            byId.Values.Where(invoice => invoice.LeaseId is not null).Select(invoice => invoice.LeaseId!.Value).ToList(), ct);
        var logs = (await reminders.ListByInvoicesAsync(ids, ct)).ToLookup(log => log.InvoiceId);

        var items = debts.Debts.Select(debt =>
        {
            byId.TryGetValue(debt.InvoiceId, out var invoice);
            var history = logs[debt.InvoiceId].OrderByDescending(log => log.CreatedAt).ToList();
            var phone = invoice?.LeaseId is { } leaseId && phones.TryGetValue(leaseId, out var number) ? number : null;
            return new ReminderDto(
                debt.InvoiceId, debt.RoomCode, debt.TenantName, phone, debt.Amount, debt.Period, debt.SinceDueDate,
                debt.DaysOverdue, invoice?.Code, invoice?.PublicToken, history.Count,
                history.FirstOrDefault()?.CreatedAt, history.FirstOrDefault()?.Channel);
        }).ToList();

        return new ReminderListDto(debts.Total, items);
    }

    // ---- Ghi nhận ----

    public async Task<ReminderLogDto> LogAsync(Guid invoiceId, ReminderRequest request, CancellationToken ct)
    {
        var invoice = await invoices.GetByIdAsync(invoiceId, ct)
            ?? throw new AppException(ErrorKind.NotFound, "invoice_not_found", "Không tìm thấy hóa đơn.");
        if (invoice.Status != InvoiceStatus.Issued || invoice.CarriedToInvoiceId is not null || invoice.Remaining <= 0)
            throw new AppException(ErrorKind.Conflict, "nothing_to_remind", "Hóa đơn này không còn nợ để nhắc.");
        if (string.IsNullOrWhiteSpace(request.Message))
            throw new AppException(ErrorKind.Validation, "message_required", "Nội dung tin là bắt buộc.");

        var log = new ReminderLog
        {
            Id = Guid.NewGuid(),
            OwnerId = invoice.OwnerId,
            InvoiceId = invoice.Id,
            Channel = request.Channel,
            Message = request.Message.Trim(),
        };
        reminders.Add(log);
        await unitOfWork.SaveChangesAsync(ct);
        return new ReminderLogDto(log.Id, log.Channel, log.CreatedAt);
    }
}
