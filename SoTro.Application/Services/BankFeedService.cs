using SoTro.Application.DTOs.Admin;
using SoTro.Application.DTOs.BankFeed;
using SoTro.Application.Interfaces.Repositories;
using SoTro.Application.Interfaces.Services;
using SoTro.Domain.Entities;
using SoTro.Domain.Enums;
using SoTro.Domain.Exceptions;

namespace SoTro.Application.Services;

/// <summary>Chủ trọ quản lý kết nối ngân hàng và xử lý các giao dịch chưa khớp.</summary>
public class BankFeedService(
    IBankFeedRepository feed,
    IInvoiceRepository invoices,
    BankReconciler reconciler,
    IEnumerable<IBankFeedProvider> providers,
    ICurrentUser currentUser,
    ITokenService tokens,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : IBankFeedService
{
    private const int PageSize = 20;
    private const int MaxSuggestions = 5;

    // Chỉ gợi ý trong các hóa đơn của khoảng này trở lại đây.
    private const int SuggestMonths = 6;

    // ---- Kết nối ----

    public async Task<BankFeedStatusDto> GetStatusAsync(CancellationToken ct)
    {
        var integration = await feed.GetIntegrationAsync(ct);
        var pending = await feed.CountAsync(BankTransactionStatus.Pending, ct);
        var connected = integration is { SecretHash.Length: > 0 };
        return new BankFeedStatusDto(
            connected, connected ? integration!.Id : null, connected ? integration!.Provider : null,
            integration?.LastReceivedAt, pending);
    }

    // Chỉ lưu bản băm nên khóa gốc chỉ trả về ở lần này.
    public async Task<BankFeedConnectionDto> ConnectAsync(BankFeedProvider provider, CancellationToken ct)
    {
        var ownerId = currentUser.UserId
            ?? throw new AppException(ErrorKind.Unauthorized, "unauthorized", "Cần đăng nhập.");
        if (!providers.Any(item => item.Provider == provider))
            throw new AppException(ErrorKind.Validation, "provider_not_supported", "Chưa hỗ trợ nhà cung cấp này.");

        var secret = tokens.GenerateToken();
        var integration = await feed.GetIntegrationAsync(ct);
        if (integration is null)
        {
            integration = new BankFeedIntegration { Id = Guid.NewGuid(), OwnerId = ownerId };
            feed.AddIntegration(integration);
        }
        integration.Provider = provider;
        integration.SecretHash = tokens.Hash(secret);
        await unitOfWork.SaveChangesAsync(ct);
        return new BankFeedConnectionDto(integration.Id, provider, secret);
    }

    // Giữ lại bản ghi vì các giao dịch cũ còn trỏ tới; xóa khóa là đủ để webhook bị từ chối.
    public async Task DisconnectAsync(CancellationToken ct)
    {
        var integration = await feed.GetIntegrationAsync(ct);
        if (integration is null) return;
        integration.SecretHash = "";
        await unitOfWork.SaveChangesAsync(ct);
    }

    // ---- Giao dịch ----

    public async Task<PageDto<BankTransactionDto>> ListAsync(BankTransactionStatus? status, int page, CancellationToken ct)
    {
        page = Math.Max(1, page);
        var (items, total) = await feed.ListTransactionsAsync(status, (page - 1) * PageSize, PageSize, ct);
        return new PageDto<BankTransactionDto>(await ToDtosAsync(items, ct), total, page, PageSize);
    }

    public async Task<BankTransactionDto> AssignAsync(Guid id, AssignTransactionRequest request, CancellationToken ct)
    {
        var transaction = await FindAsync(id, ct);
        if (transaction.Status == BankTransactionStatus.Matched)
            throw new AppException(ErrorKind.Conflict, "transaction_matched", "Giao dịch này đã khớp hóa đơn rồi.");
        if (transaction.Reason == BankTransactionReason.Outgoing)
            throw new AppException(ErrorKind.Conflict, "transaction_outgoing", "Đây không phải tiền vào tài khoản.");

        var invoice = await FindInvoiceAsync(request, ct);
        if (invoice.Status != InvoiceStatus.Issued)
            throw new AppException(ErrorKind.Conflict, "invoice_not_payable", "Chỉ thu tiền trên hóa đơn đã phát hành.");
        if (invoice.CarriedToInvoiceId is not null)
            throw new AppException(ErrorKind.Conflict, "invoice_carried",
                "Số còn lại đã chuyển sang hóa đơn kỳ sau, hãy thu ở hóa đơn đó.");

        reconciler.Settle(transaction, invoice);
        await unitOfWork.SaveChangesAsync(ct);
        return (await ToDtosAsync([transaction], ct))[0];
    }

    public async Task<BankTransactionDto> IgnoreAsync(Guid id, CancellationToken ct)
    {
        var transaction = await FindPendingAsync(id, ct);
        transaction.Status = BankTransactionStatus.Ignored;
        transaction.Reason = BankTransactionReason.Manual;
        await unitOfWork.SaveChangesAsync(ct);
        return (await ToDtosAsync([transaction], ct))[0];
    }

    public async Task<BankTransactionDto> RematchAsync(Guid id, CancellationToken ct)
    {
        var transaction = await FindPendingAsync(id, ct);
        await reconciler.MatchAsync(transaction, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return (await ToDtosAsync([transaction], ct))[0];
    }

    // ---- Hỗ trợ ----

    private async Task<BankTransaction> FindAsync(Guid id, CancellationToken ct) =>
        await feed.GetTransactionAsync(id, ct)
        ?? throw new AppException(ErrorKind.NotFound, "transaction_not_found", "Không tìm thấy giao dịch.");

    private async Task<BankTransaction> FindPendingAsync(Guid id, CancellationToken ct)
    {
        var transaction = await FindAsync(id, ct);
        if (transaction.Status != BankTransactionStatus.Pending)
            throw new AppException(ErrorKind.Conflict, "transaction_not_pending", "Giao dịch này không còn chờ xử lý.");
        return transaction;
    }

    // Chọn hóa đơn theo id, không có thì theo mã.
    private async Task<Invoice> FindInvoiceAsync(AssignTransactionRequest request, CancellationToken ct)
    {
        Invoice? invoice;
        if (request.InvoiceId is { } invoiceId)
            invoice = await invoices.GetByIdAsync(invoiceId, ct);
        else if (!string.IsNullOrWhiteSpace(request.InvoiceCode))
            invoice = (await invoices.ListByCodesAsync([request.InvoiceCode.Trim().ToUpperInvariant()], ct))
                .FirstOrDefault();
        else
            throw new AppException(ErrorKind.Validation, "invoice_required", "Chọn hóa đơn cần gán.");

        return invoice ?? throw new AppException(ErrorKind.NotFound, "invoice_not_found", "Không tìm thấy hóa đơn.");
    }

    // Kèm hóa đơn đã khớp, và với giao dịch chờ thì gợi ý hóa đơn còn nợ đúng bằng số tiền.
    private async Task<IReadOnlyList<BankTransactionDto>> ToDtosAsync(List<BankTransaction> items, CancellationToken ct)
    {
        var matchedIds = items.Where(item => item.InvoiceId is not null).Select(item => item.InvoiceId!.Value).Distinct().ToList();
        var matched = matchedIds.Count == 0
            ? []
            : (await invoices.ListByIdsAsync(matchedIds, ct)).ToDictionary(invoice => invoice.Id);

        var open = new List<Invoice>();
        if (items.Any(item => item.Status == BankTransactionStatus.Pending))
        {
            var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime.AddHours(7));
            open = await invoices.ListOpenAsync(new DateOnly(today.Year, today.Month, 1).AddMonths(-SuggestMonths), ct);
        }

        return items.Select(item => new BankTransactionDto(
            item.Id, item.Amount, item.Content, item.TransferredAt, item.Status, item.Reason,
            item.InvoiceId is { } invoiceId && matched.TryGetValue(invoiceId, out var invoice) ? Brief(invoice) : null,
            item.Status != BankTransactionStatus.Pending
                ? []
                : open.Where(invoice => invoice.Remaining == item.Amount)
                    .OrderByDescending(invoice => invoice.Period).Take(MaxSuggestions).Select(Brief).ToList()))
            .ToList();
    }

    private static InvoiceBriefDto Brief(Invoice invoice) => new(
        invoice.Id, invoice.Code ?? "", invoice.RoomCode, invoice.TenantName, invoice.Period, invoice.Remaining);
}
