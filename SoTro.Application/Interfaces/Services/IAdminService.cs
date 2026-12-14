using System.Net;
using SoTro.Application.DTOs.Admin;
using SoTro.Domain.Enums;

namespace SoTro.Application.Interfaces.Services;

/// <summary>Thao tác của quản trị viên hệ thống.</summary>
public interface IAdminService
{
    /// <summary>Số liệu toàn hệ thống.</summary>
    Task<AdminOverviewDto> GetOverviewAsync(CancellationToken ct);

    /// <summary>Danh sách chủ trọ theo trang.</summary>
    Task<PageDto<AdminOwnerDto>> ListOwnersAsync(string? search, UserStatus? status, int page, CancellationToken ct);

    /// <summary>Chi tiết một chủ trọ.</summary>
    Task<AdminOwnerDetailDto> GetOwnerAsync(Guid id, CancellationToken ct);

    /// <summary>Lịch sử đăng nhập của một chủ trọ, theo trang.</summary>
    Task<PageDto<LoginEventDto>> ListLoginsAsync(Guid ownerId, int page, CancellationToken ct);

    /// <summary>Khóa tài khoản và thu hồi mọi phiên.</summary>
    Task LockAsync(Guid ownerId, string reason, IPAddress? ip, CancellationToken ct);

    /// <summary>Mở khóa tài khoản.</summary>
    Task UnlockAsync(Guid ownerId, IPAddress? ip, CancellationToken ct);

    /// <summary>Gửi email đặt lại mật khẩu cho chủ trọ.</summary>
    Task ResetPasswordAsync(Guid ownerId, IPAddress? ip, CancellationToken ct);

    /// <summary>Nhật ký theo trang.</summary>
    Task<PageDto<AuditLogDto>> ListLogsAsync(int page, CancellationToken ct);
}
