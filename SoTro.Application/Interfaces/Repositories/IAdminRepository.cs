using SoTro.Application.DTOs.Admin;
using SoTro.Domain.Entities;
using SoTro.Domain.Enums;

namespace SoTro.Application.Interfaces.Repositories;

/// <summary>Truy vấn xuyên mọi chủ trọ, chỉ dùng cho quản trị.</summary>
public interface IAdminRepository
{
    /// <summary>Trạng thái và ngày đăng ký của mọi chủ trọ.</summary>
    Task<List<(UserStatus Status, DateTimeOffset CreatedAt)>> ListOwnerSummariesAsync(CancellationToken ct);

    /// <summary>Tìm chủ trọ theo tên, email, số điện thoại; mới đăng ký đứng trước.</summary>
    Task<(List<User> Items, int Total)> SearchOwnersAsync(
        string? search, UserStatus? status, int skip, int take, CancellationToken ct);

    /// <summary>Chủ trọ theo Id. Tài khoản admin không tính.</summary>
    Task<User?> GetOwnerAsync(Guid id, CancellationToken ct);

    /// <summary>Số nhà trọ và phòng của từng chủ trọ; chủ trọ chưa có nhà thì không có mặt.</summary>
    Task<Dictionary<Guid, OwnedCounts>> CountOwnedAsync(IReadOnlyCollection<Guid> ownerIds, CancellationToken ct);

    /// <summary>Tổng số nhà trọ và phòng.</summary>
    Task<OwnedCounts> CountAllAsync(CancellationToken ct);

    /// <summary>Số liệu một kỳ, của một chủ trọ hoặc toàn hệ thống.</summary>
    Task<BillingStatsDto> GetBillingStatsAsync(DateOnly period, Guid? ownerId, CancellationToken ct);

    /// <summary>Các nhà trọ của chủ trọ kèm số phòng đang thuê.</summary>
    Task<List<AdminPropertyDto>> ListPropertiesAsync(Guid ownerId, CancellationToken ct);

    /// <summary>Các lần đăng nhập của một tài khoản, mới nhất đứng trước.</summary>
    Task<(List<LoginEvent> Items, int Total)> ListLoginsAsync(Guid userId, int skip, int take, CancellationToken ct);

    /// <summary>Nhật ký mới nhất đứng trước.</summary>
    Task<(List<AuditLog> Items, int Total)> ListLogsAsync(int skip, int take, CancellationToken ct);

    /// <summary>Thêm dòng nhật ký (chưa lưu).</summary>
    void AddLog(AuditLog log);
}
