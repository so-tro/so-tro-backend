using SoTro.Domain.Common;

namespace SoTro.Domain.Entities;

/// <summary>Người thuê đại diện. Không có tài khoản đăng nhập.</summary>
public class Tenant : AuditableEntity
{
    /// <summary>Khóa chính.</summary>
    public Guid Id { get; set; }

    /// <summary>Chủ trọ quản lý.</summary>
    public Guid OwnerId { get; set; }

    /// <summary>Họ và tên.</summary>
    public string FullName { get; set; } = null!;

    /// <summary>Số điện thoại, cũng là số Zalo.</summary>
    public string? Phone { get; set; }
}
