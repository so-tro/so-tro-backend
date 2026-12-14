using System.ComponentModel.DataAnnotations;
using SoTro.Domain.Enums;

namespace SoTro.Application.DTOs.Admin;

/// <summary>Số chủ trọ theo trạng thái.</summary>
public record OwnerCountsDto(int Total, int Active, int Pending, int Locked);

/// <summary>Số chủ trọ đăng ký mới trong một tháng.</summary>
public record MonthCountDto(DateOnly Month, int Count);

/// <summary>Số nhà trọ và phòng của một chủ trọ.</summary>
public record OwnedCounts(int Properties, int Rooms);

/// <summary>Một chủ trọ trong danh sách.</summary>
public record AdminOwnerDto(
    Guid Id, string FullName, string? Email, string? Phone, UserStatus Status,
    int Properties, int Rooms, DateTimeOffset CreatedAt, DateTimeOffset? LastLoginAt);

/// <summary>Một trang danh sách.</summary>
public record PageDto<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

/// <summary>Hóa đơn đã phát hành của một kỳ và tiền thu trong tháng đó.</summary>
public record BillingStatsDto(int Invoices, int PaidInvoices, long Collected);

/// <summary>Một nhà trọ của chủ trọ. Không kèm dữ liệu khách thuê.</summary>
public record AdminPropertyDto(Guid Id, string Name, string Address, int Rooms, int OccupiedRooms);

/// <summary>Chi tiết một chủ trọ.</summary>
public record AdminOwnerDetailDto(
    AdminOwnerDto Owner, DateOnly Period, BillingStatsDto Billing, IReadOnlyList<AdminPropertyDto> Properties);

/// <summary>Một dòng nhật ký.</summary>
public record AuditLogDto(
    Guid Id, DateTimeOffset At, string AdminName, AuditAction Action,
    Guid TargetId, string TargetName, string? Detail, string? Ip);

/// <summary>Một lần đăng nhập.</summary>
public record LoginEventDto(
    Guid Id, DateTimeOffset At, LoginResult Result, LoginMethod Method, string? Ip, string? UserAgent);

/// <summary>Số liệu toàn hệ thống.</summary>
public record AdminOverviewDto(
    OwnerCountsDto Owners, int Properties, int Rooms, DateOnly Period, BillingStatsDto Billing,
    IReadOnlyList<MonthCountDto> NewOwners, IReadOnlyList<AdminOwnerDto> RecentOwners,
    IReadOnlyList<AuditLogDto> RecentActions);

/// <summary>Khóa tài khoản, bắt buộc ghi lý do.</summary>
public record LockOwnerRequest([Required, MaxLength(500)] string Reason);
