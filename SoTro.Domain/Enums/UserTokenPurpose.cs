namespace SoTro.Domain.Enums;

/// <summary>Mục đích của mã dùng một lần.</summary>
public enum UserTokenPurpose
{
    /// <summary>Xác thực email</summary>
    EmailVerification,
    /// <summary>Đặt lại mật khẩu</summary>
    PasswordReset,
}
