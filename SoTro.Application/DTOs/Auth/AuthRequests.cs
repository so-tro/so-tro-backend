using System.ComponentModel.DataAnnotations;

namespace SoTro.Application.DTOs.Auth;

/// <summary>Đăng ký tài khoản chủ trọ.</summary>
public class RegisterRequest
{
    /// <summary>Email đăng nhập.</summary>
    [Required, EmailAddress, MaxLength(254)]
    public string Email { get; set; } = "";

    /// <summary>Số điện thoại (tùy chọn).</summary>
    [MaxLength(20)]
    public string? Phone { get; set; }

    /// <summary>Họ và tên.</summary>
    [Required, MaxLength(100)]
    public string FullName { get; set; } = "";

    /// <summary>Mật khẩu, 8 đến 128 ký tự, có chữ và số.</summary>
    [Required, MaxLength(128)]
    public string Password { get; set; } = "";

    /// <summary>Đã đồng ý điều khoản sử dụng.</summary>
    public bool AcceptTerms { get; set; }
}

/// <summary>Đăng nhập bằng email hoặc số điện thoại.</summary>
public class LoginRequest
{
    /// <summary>Email hoặc số điện thoại.</summary>
    [Required, MaxLength(254)]
    public string Login { get; set; } = "";

    /// <summary>Mật khẩu.</summary>
    [Required, MaxLength(128)]
    public string Password { get; set; } = "";
}

/// <summary>Đăng nhập bằng Google.</summary>
public class GoogleLoginRequest
{
    /// <summary>ID token do Google cấp cho frontend.</summary>
    [Required, MaxLength(4096)]
    public string IdToken { get; set; } = "";

    /// <summary>Đồng ý điều khoản. Bắt buộc khi Google tạo tài khoản mới.</summary>
    public bool AcceptTerms { get; set; }
}

/// <summary>Xác thực email bằng mã trong link.</summary>
public class VerifyEmailRequest
{
    /// <summary>Mã trong link email.</summary>
    [Required, MaxLength(200)]
    public string Token { get; set; } = "";
}

/// <summary>Yêu cầu chỉ cần email (gửi lại xác thực, quên mật khẩu).</summary>
public class EmailRequest
{
    /// <summary>Email tài khoản.</summary>
    [Required, EmailAddress, MaxLength(254)]
    public string Email { get; set; } = "";
}

/// <summary>Đặt lại mật khẩu bằng mã trong link.</summary>
public class ResetPasswordRequest
{
    /// <summary>Mã trong link email.</summary>
    [Required, MaxLength(200)]
    public string Token { get; set; } = "";

    /// <summary>Mật khẩu mới.</summary>
    [Required, MaxLength(128)]
    public string NewPassword { get; set; } = "";
}

/// <summary>Đổi mật khẩu khi đã đăng nhập.</summary>
public class ChangePasswordRequest
{
    /// <summary>Mật khẩu hiện tại. Bỏ trống nếu tài khoản chưa có mật khẩu (chỉ dùng Google).</summary>
    [MaxLength(128)]
    public string? CurrentPassword { get; set; }

    /// <summary>Mật khẩu mới.</summary>
    [Required, MaxLength(128)]
    public string NewPassword { get; set; } = "";
}
