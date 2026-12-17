using Microsoft.EntityFrameworkCore;
using SoTro.Application.Interfaces.Repositories;
using SoTro.Domain.Entities;
using SoTro.Domain.Enums;
using SoTro.Infrastructure.Data;

namespace SoTro.Infrastructure.Repositories;

/// <summary>Truy vấn kết nối và giao dịch ngân hàng. Lọc theo chủ trọ do query filter, trừ nơi ghi chú.</summary>
public class BankFeedRepository(AppDbContext db) : IBankFeedRepository
{
    // ---- Kết nối ----

    public Task<BankFeedIntegration?> GetIntegrationAsync(CancellationToken ct) =>
        db.BankFeedIntegrations.FirstOrDefaultAsync(ct);

    // Bỏ filter vì webhook chưa đăng nhập; chủ trọ chỉ được biết sau khi xác thực khóa.
    public Task<BankFeedIntegration?> FindIntegrationAsync(Guid id, CancellationToken ct) =>
        db.BankFeedIntegrations.IgnoreQueryFilters().FirstOrDefaultAsync(integration => integration.Id == id, ct);

    public void AddIntegration(BankFeedIntegration integration) => db.BankFeedIntegrations.Add(integration);

    // ---- Giao dịch ----

    public Task<BankTransaction?> GetTransactionAsync(Guid id, CancellationToken ct) =>
        db.BankTransactions.FirstOrDefaultAsync(transaction => transaction.Id == id, ct);

    public Task<bool> TransactionExistsAsync(Guid integrationId, string externalId, CancellationToken ct) =>
        db.BankTransactions.AnyAsync(
            transaction => transaction.IntegrationId == integrationId && transaction.ExternalId == externalId, ct);

    public void AddTransaction(BankTransaction transaction) => db.BankTransactions.Add(transaction);

    public async Task<(List<BankTransaction> Items, int Total)> ListTransactionsAsync(
        BankTransactionStatus? status, int skip, int take, CancellationToken ct)
    {
        var query = db.BankTransactions.AsQueryable();
        if (status is not null) query = query.Where(transaction => transaction.Status == status);

        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(transaction => transaction.TransferredAt)
            .ThenByDescending(transaction => transaction.CreatedAt)
            .Skip(skip).Take(take).ToListAsync(ct);
        return (items, total);
    }

    public Task<int> CountAsync(BankTransactionStatus status, CancellationToken ct) =>
        db.BankTransactions.CountAsync(transaction => transaction.Status == status, ct);
}
