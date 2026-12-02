namespace SoTro.Application.Options;

/// <summary>Cấu hình luồng tài khoản, lấy từ mục "Auth".</summary>
public class AuthOptions
{
    /// <summary>Tên mục cấu hình.</summary>
    public const string Section = "Auth";

    /// <summary>Địa chỉ gốc của frontend, dùng dựng link trong email.</summary>
    public string FrontendBaseUrl { get; set; } = "http://localhost:3000";

    /// <summary>Số lần đăng nhập sai liên tiếp thì khóa tạm.</summary>
    public int MaxFailedAttempts { get; set; } = 5;

    /// <summary>Thời gian khóa tạm (phút).</summary>
    public int LockoutMinutes { get; set; } = 15;

    /// <summary>Hiệu lực mã xác thực email (giờ).</summary>
    public int EmailVerificationHours { get; set; } = 24;

    /// <summary>Hiệu lực mã đặt lại mật khẩu (phút).</summary>
    public int PasswordResetMinutes { get; set; } = 30;

    /// <summary>Khoảng cách tối thiểu giữa hai lần gửi lại email (giây).</summary>
    public int ResendCooldownSeconds { get; set; } = 60;

    /// <summary>Google OAuth Client ID. Để trống thì tắt đăng nhập Google.</summary>
    public string GoogleClientId { get; set; } = "";
}
