using SoTro.Domain.Common;
using SoTro.Domain.Enums;

namespace SoTro.Domain.Entities;

/// <summary>Tài khoản chủ trọ hoặc admin. Phải có email hoặc số điện thoại. Người thuê không có tài khoản.</summary>
public class User : AuditableEntity
{
    /// <summary>Khóa chính.</summary>
    public Guid Id { get; set; }

    /// <summary>Email đăng nhập, lưu dạng chữ thường. Phải có email hoặc số điện thoại.</summary>
    public string? Email { get; set; }

    /// <summary>Số điện thoại đăng nhập.</summary>
    public string? Phone { get; set; }

    /// <summary>Bản băm mật khẩu, không lưu mật khẩu gốc. Null nếu chỉ đăng nhập bằng Google.</summary>
    public string? PasswordHash { get; set; }

    /// <summary>Mã định danh tài khoản Google (sub). Null nếu chưa liên kết Google.</summary>
    public string? GoogleSubject { get; set; }

    /// <summary>Đổi khi đổi mật khẩu hoặc khóa tài khoản, để vô hiệu phiên cũ.</summary>
    public string SecurityStamp { get; set; } = null!;

    /// <summary>Họ và tên.</summary>
    public string FullName { get; set; } = null!;

    /// <summary>Vai trò.</summary>
    public UserRole Role { get; set; }

    /// <summary>Trạng thái tài khoản.</summary>
    public UserStatus Status { get; set; } = UserStatus.PendingVerification;

    /// <summary>Thời điểm xác thực email. Null là chưa xác thực.</summary>
    public DateTimeOffset? EmailConfirmedAt { get; set; }

    /// <summary>Thời điểm đồng ý điều khoản sử dụng.</summary>
    public DateTimeOffset? TermsAcceptedAt { get; set; }

    /// <summary>Số lần đăng nhập sai liên tiếp.</summary>
    public int AccessFailedCount { get; set; }

    /// <summary>Khóa tạm đến thời điểm này do đăng nhập sai nhiều lần.</summary>
    public DateTimeOffset? LockoutEndAt { get; set; }

    /// <summary>Lần đăng nhập gần nhất.</summary>
    public DateTimeOffset? LastLoginAt { get; set; }

    /// <summary>Các phiên đăng nhập.</summary>
    public ICollection<RefreshToken> RefreshTokens { get; set; } = [];
}
