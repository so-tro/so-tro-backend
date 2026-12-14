namespace SoTro.Domain.Enums;

/// <summary>Thao tác của quản trị viên.</summary>
public enum AuditAction
{
    /// <summary>Khóa tài khoản</summary>
    LockOwner,
    /// <summary>Mở khóa tài khoản</summary>
    UnlockOwner,
    /// <summary>Gửi đặt lại mật khẩu</summary>
    ResetPassword,
}
