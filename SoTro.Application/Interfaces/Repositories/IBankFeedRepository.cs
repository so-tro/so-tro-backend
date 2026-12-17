using SoTro.Domain.Entities;
using SoTro.Domain.Enums;

namespace SoTro.Application.Interfaces.Repositories;

/// <summary>Truy vấn kết nối và giao dịch ngân hàng.</summary>
public interface IBankFeedRepository
{
    /// <summary>Kết nối của chủ trọ hiện tại. Null nếu chưa có.</summary>
    Task<BankFeedIntegration?> GetIntegrationAsync(CancellationToken ct);

    /// <summary>Tìm kết nối theo id, không lọc theo chủ trọ vì webhook chưa biết là của ai.</summary>
    Task<BankFeedIntegration?> FindIntegrationAsync(Guid id, CancellationToken ct);

    /// <summary>Thêm kết nối (chưa lưu).</summary>
    void AddIntegration(BankFeedIntegration integration);

    /// <summary>Giao dịch của chủ trọ hiện tại. Null nếu không có.</summary>
    Task<BankTransaction?> GetTransactionAsync(Guid id, CancellationToken ct);

    /// <summary>Đã nhận giao dịch này từ kết nối chưa.</summary>
    Task<bool> TransactionExistsAsync(Guid integrationId, string externalId, CancellationToken ct);

    /// <summary>Thêm giao dịch (chưa lưu).</summary>
    void AddTransaction(BankTransaction transaction);

    /// <summary>Một trang giao dịch, mới nhất trước, kèm tổng số.</summary>
    Task<(List<BankTransaction> Items, int Total)> ListTransactionsAsync(
        BankTransactionStatus? status, int skip, int take, CancellationToken ct);

    /// <summary>Số giao dịch theo trạng thái.</summary>
    Task<int> CountAsync(BankTransactionStatus status, CancellationToken ct);
}
