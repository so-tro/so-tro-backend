namespace SoTro.Domain.Enums;

/// <summary>Kết quả một lần đăng nhập.</summary>
public enum LoginResult
{
    /// <summary>Thành công</summary>
    Success,
    /// <summary>Sai mật khẩu</summary>
    WrongPassword,
    /// <summary>Đang bị khóa tạm do sai nhiều lần</summary>
    TemporarilyLocked,
    /// <summary>Tài khoản bị khóa</summary>
    AccountLocked,
    /// <summary>Chưa xác thực email</summary>
    EmailNotVerified,
}

/// <summary>Cách đăng nhập.</summary>
public enum LoginMethod
{
    /// <summary>Mật khẩu</summary>
    Password,
    /// <summary>Google</summary>
    Google,
}
