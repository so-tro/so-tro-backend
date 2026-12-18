using SoTro.Domain.Entities;

namespace SoTro.Application.Interfaces.Repositories;

/// <summary>Truy vấn lịch sử nhắc nợ.</summary>
public interface IReminderRepository
{
    /// <summary>Các lần nhắc của những hóa đơn này, mới nhất trước.</summary>
    Task<List<ReminderLog>> ListByInvoicesAsync(IReadOnlyCollection<Guid> invoiceIds, CancellationToken ct);

    /// <summary>Số điện thoại khách của từng đợt thuê. Đợt thuê không có số thì không có trong kết quả.</summary>
    Task<Dictionary<Guid, string>> ListPhonesAsync(IReadOnlyCollection<Guid> leaseIds, CancellationToken ct);

    /// <summary>Thêm một lần nhắc (chưa lưu).</summary>
    void Add(ReminderLog log);
}
