using SoTro.Domain.Common;
using SoTro.Domain.Enums;

namespace SoTro.Domain.Entities;

/// <summary>Mã dùng một lần để xác thực email hoặc đặt lại mật khẩu, chỉ lưu bản băm.</summary>
public class UserToken : AuditableEntity
{
    /// <summary>Khóa chính.</summary>
    public Guid Id { get; set; }

    /// <summary>Tài khoản được cấp mã.</summary>
    public Guid UserId { get; set; }

    /// <summary>Mục đích: xác thực email hoặc đặt lại mật khẩu.</summary>
    public UserTokenPurpose Purpose { get; set; }

    /// <summary>Bản băm của mã.</summary>
    public string TokenHash { get; set; } = null!;

    /// <summary>Thời điểm hết hạn. Đặt lại mật khẩu có hiệu lực 30 phút.</summary>
    public DateTimeOffset ExpiresAt { get; set; }

    /// <summary>Thời điểm đã dùng. Mã chỉ dùng một lần.</summary>
    public DateTimeOffset? UsedAt { get; set; }

    /// <summary>Tài khoản được cấp mã.</summary>
    public User User { get; set; } = null!;
}
