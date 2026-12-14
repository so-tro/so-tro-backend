using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SoTro.Application.DTOs.Admin;
using SoTro.Application.Interfaces.Services;
using SoTro.Domain.Enums;

namespace SoTro.Api.Controllers;

/// <summary>Quản trị hệ thống. Chủ trọ gọi vào bị từ chối.</summary>
[ApiController]
[Route("api/v1/admin")]
[Authorize(Policy = "Admin")]
public class AdminController(IAdminService admin) : ControllerBase
{
    /// <summary>Số liệu toàn hệ thống.</summary>
    [HttpGet("overview")]
    public async Task<ActionResult<AdminOverviewDto>> Overview(CancellationToken ct) =>
        await admin.GetOverviewAsync(ct);

    /// <summary>Danh sách chủ trọ.</summary>
    [HttpGet("owners")]
    public async Task<ActionResult<PageDto<AdminOwnerDto>>> Owners(
        string? search, UserStatus? status, CancellationToken ct, int page = 1) =>
        await admin.ListOwnersAsync(search, status, page, ct);

    /// <summary>Chi tiết chủ trọ.</summary>
    [HttpGet("owners/{id:guid}")]
    public async Task<ActionResult<AdminOwnerDetailDto>> Owner(Guid id, CancellationToken ct) =>
        await admin.GetOwnerAsync(id, ct);

    /// <summary>Lịch sử đăng nhập.</summary>
    [HttpGet("owners/{id:guid}/logins")]
    public async Task<ActionResult<PageDto<LoginEventDto>>> Logins(Guid id, CancellationToken ct, int page = 1) =>
        await admin.ListLoginsAsync(id, page, ct);

    /// <summary>Khóa tài khoản.</summary>
    [HttpPost("owners/{id:guid}/lock")]
    public async Task<IActionResult> Lock(Guid id, LockOwnerRequest request, CancellationToken ct)
    {
        await admin.LockAsync(id, request.Reason, HttpContext.Connection.RemoteIpAddress, ct);
        return NoContent();
    }

    /// <summary>Mở khóa tài khoản.</summary>
    [HttpPost("owners/{id:guid}/unlock")]
    public async Task<IActionResult> Unlock(Guid id, CancellationToken ct)
    {
        await admin.UnlockAsync(id, HttpContext.Connection.RemoteIpAddress, ct);
        return NoContent();
    }

    /// <summary>Gửi email đặt lại mật khẩu.</summary>
    [HttpPost("owners/{id:guid}/reset-password")]
    public async Task<IActionResult> ResetPassword(Guid id, CancellationToken ct)
    {
        await admin.ResetPasswordAsync(id, HttpContext.Connection.RemoteIpAddress, ct);
        return NoContent();
    }

    /// <summary>Nhật ký hoạt động.</summary>
    [HttpGet("audit-logs")]
    public async Task<ActionResult<PageDto<AuditLogDto>>> AuditLogs(CancellationToken ct, int page = 1) =>
        await admin.ListLogsAsync(page, ct);
}
