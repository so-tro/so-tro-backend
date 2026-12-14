using System.Net;
using SoTro.Application.DTOs.Admin;
using SoTro.Application.Interfaces.Repositories;
using SoTro.Application.Interfaces.Services;
using SoTro.Domain.Entities;
using SoTro.Domain.Enums;
using SoTro.Domain.Exceptions;

namespace SoTro.Application.Services;

/// <summary>Quản lý chủ trọ và ghi nhật ký mọi thao tác.</summary>
public class AdminService(
    IAdminRepository admin,
    IRefreshTokenRepository refreshTokens,
    IUnitOfWork unitOfWork,
    IAuthService auth,
    ICurrentUser currentUser,
    TimeProvider clock) : IAdminService
{
    private const int PageSize = 20;
    private const int Months = 6;
    private const int Recent = 5;

    // Giờ Việt Nam, để mốc tháng khớp với người dùng.
    private static readonly TimeSpan Offset = TimeSpan.FromHours(7);

    public async Task<AdminOverviewDto> GetOverviewAsync(CancellationToken ct)
    {
        var period = CurrentPeriod();

        // ---- Chủ trọ ----
        var owners = await admin.ListOwnerSummariesAsync(ct);
        int Count(UserStatus status) => owners.Count(owner => owner.Status == status);
        var newOwners = Enumerable.Range(1 - Months, Months).Select(offset =>
        {
            var month = period.AddMonths(offset);
            return new MonthCountDto(month, owners.Count(owner => MonthOf(owner.CreatedAt) == month));
        }).ToList();

        // ---- Hoạt động gần đây ----
        var (recentOwners, _) = await admin.SearchOwnersAsync(null, null, 0, Recent, ct);
        var (logs, _) = await admin.ListLogsAsync(0, Recent, ct);
        var all = await admin.CountAllAsync(ct);

        return new AdminOverviewDto(
            new OwnerCountsDto(owners.Count, Count(UserStatus.Active),
                Count(UserStatus.PendingVerification), Count(UserStatus.Locked)),
            all.Properties, all.Rooms, period,
            await admin.GetBillingStatsAsync(period, null, ct),
            newOwners, await ToOwnerDtosAsync(recentOwners, ct), logs.Select(ToDto).ToList());
    }

    public async Task<PageDto<AdminOwnerDto>> ListOwnersAsync(
        string? search, UserStatus? status, int page, CancellationToken ct)
    {
        page = Math.Max(page, 1);
        var (items, total) = await admin.SearchOwnersAsync(search, status, (page - 1) * PageSize, PageSize, ct);
        return new PageDto<AdminOwnerDto>(await ToOwnerDtosAsync(items, ct), total, page, PageSize);
    }

    public async Task<AdminOwnerDetailDto> GetOwnerAsync(Guid id, CancellationToken ct)
    {
        var owner = await FindOwnerAsync(id, ct);
        var period = CurrentPeriod();
        var dtos = await ToOwnerDtosAsync([owner], ct);
        return new AdminOwnerDetailDto(dtos[0], period,
            await admin.GetBillingStatsAsync(period, id, ct), await admin.ListPropertiesAsync(id, ct));
    }

    public async Task<PageDto<LoginEventDto>> ListLoginsAsync(Guid ownerId, int page, CancellationToken ct)
    {
        await FindOwnerAsync(ownerId, ct);
        page = Math.Max(page, 1);
        var (items, total) = await admin.ListLoginsAsync(ownerId, (page - 1) * PageSize, PageSize, ct);
        return new PageDto<LoginEventDto>(items.Select(item => new LoginEventDto(
            item.Id, item.CreatedAt, item.Result, item.Method, item.Ip?.ToString(), item.UserAgent)).ToList(),
            total, page, PageSize);
    }

    // Đổi SecurityStamp và thu hồi refresh token. Access token đã cấp còn dùng được đến khi hết hạn.
    public async Task LockAsync(Guid ownerId, string reason, IPAddress? ip, CancellationToken ct)
    {
        reason = reason.Trim();
        if (reason.Length == 0)
            throw new AppException(ErrorKind.Validation, "reason_required", "Cần ghi lý do khóa tài khoản.");
        var owner = await FindOwnerAsync(ownerId, ct);
        if (owner.Status == UserStatus.Locked)
            throw new AppException(ErrorKind.Conflict, "already_locked", "Tài khoản đang bị khóa.");

        owner.Status = UserStatus.Locked;
        owner.SecurityStamp = Guid.NewGuid().ToString("N");
        Log(AuditAction.LockOwner, ownerId, reason, ip);
        await unitOfWork.SaveChangesAsync(ct);
        await refreshTokens.RevokeAllActiveAsync(ownerId, clock.GetUtcNow(), ct);
    }

    // Trả về trạng thái trước khi khóa: chưa xác thực email thì vẫn phải xác thực.
    public async Task UnlockAsync(Guid ownerId, IPAddress? ip, CancellationToken ct)
    {
        var owner = await FindOwnerAsync(ownerId, ct);
        if (owner.Status != UserStatus.Locked)
            throw new AppException(ErrorKind.Conflict, "not_locked", "Tài khoản không bị khóa.");

        owner.Status = owner.EmailConfirmedAt is null ? UserStatus.PendingVerification : UserStatus.Active;
        owner.AccessFailedCount = 0;
        owner.LockoutEndAt = null;
        Log(AuditAction.UnlockOwner, ownerId, null, ip);
        await unitOfWork.SaveChangesAsync(ct);
    }

    // Admin không đặt hay xem mật khẩu, chỉ gửi link để chủ trọ tự đặt.
    public async Task ResetPasswordAsync(Guid ownerId, IPAddress? ip, CancellationToken ct)
    {
        var owner = await FindOwnerAsync(ownerId, ct);
        if (owner.Status == UserStatus.Locked)
            throw new AppException(ErrorKind.Conflict, "owner_locked", "Mở khóa tài khoản trước khi đặt lại mật khẩu.");
        if (owner.Email is null)
            throw new AppException(ErrorKind.Conflict, "owner_without_email", "Tài khoản này không có email.");

        await auth.ForgotPasswordAsync(owner.Email, ct);
        Log(AuditAction.ResetPassword, ownerId, "Yêu cầu gửi email đặt lại mật khẩu", ip);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<PageDto<AuditLogDto>> ListLogsAsync(int page, CancellationToken ct)
    {
        page = Math.Max(page, 1);
        var (items, total) = await admin.ListLogsAsync((page - 1) * PageSize, PageSize, ct);
        return new PageDto<AuditLogDto>(items.Select(ToDto).ToList(), total, page, PageSize);
    }

    // ---- Hỗ trợ ----

    private async Task<User> FindOwnerAsync(Guid id, CancellationToken ct) =>
        await admin.GetOwnerAsync(id, ct)
        ?? throw new AppException(ErrorKind.NotFound, "owner_not_found", "Không tìm thấy chủ trọ.");

    private async Task<List<AdminOwnerDto>> ToOwnerDtosAsync(List<User> owners, CancellationToken ct)
    {
        var counts = await admin.CountOwnedAsync(owners.Select(owner => owner.Id).ToList(), ct);
        return owners.Select(owner =>
        {
            var owned = counts.GetValueOrDefault(owner.Id) ?? new OwnedCounts(0, 0);
            return new AdminOwnerDto(owner.Id, owner.FullName, owner.Email, owner.Phone, owner.Status,
                owned.Properties, owned.Rooms, owner.CreatedAt, owner.LastLoginAt);
        }).ToList();
    }

    private void Log(AuditAction action, Guid targetId, string? detail, IPAddress? ip) =>
        admin.AddLog(new AuditLog
        {
            Id = Guid.NewGuid(),
            AdminId = currentUser.UserId
                ?? throw new AppException(ErrorKind.Unauthorized, "unauthorized", "Phiên đăng nhập không hợp lệ."),
            Action = action,
            TargetUserId = targetId,
            Detail = detail,
            Ip = ip,
        });

    private DateOnly CurrentPeriod() => MonthOf(clock.GetUtcNow());

    private static DateOnly MonthOf(DateTimeOffset at)
    {
        var local = at.ToOffset(Offset);
        return new DateOnly(local.Year, local.Month, 1);
    }

    private static AuditLogDto ToDto(AuditLog log) => new(
        log.Id, log.CreatedAt, log.Admin.FullName, log.Action,
        log.TargetUserId, log.TargetUser.FullName, log.Detail, log.Ip?.ToString());
}
