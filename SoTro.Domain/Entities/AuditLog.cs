using System.Net;
using SoTro.Domain.Common;
using SoTro.Domain.Enums;

namespace SoTro.Domain.Entities;

/// <summary>Nhật ký thao tác của quản trị viên. Chỉ thêm, không sửa, không xóa.</summary>
public class AuditLog : AuditableEntity
{
    /// <summary>Khóa chính.</summary>
    public Guid Id { get; set; }

    /// <summary>Quản trị viên thực hiện.</summary>
    public Guid AdminId { get; set; }

    /// <summary>Hành động.</summary>
    public AuditAction Action { get; set; }

    /// <summary>Tài khoản bị tác động.</summary>
    public Guid TargetUserId { get; set; }

    /// <summary>Chi tiết, ví dụ lý do khóa.</summary>
    public string? Detail { get; set; }

    /// <summary>Địa chỉ IP của quản trị viên.</summary>
    public IPAddress? Ip { get; set; }

    /// <summary>Tài khoản quản trị viên.</summary>
    public User Admin { get; set; } = null!;

    /// <summary>Tài khoản bị tác động.</summary>
    public User TargetUser { get; set; } = null!;
}
