namespace SoTro.Application.Options;

/// <summary>Cấu hình JWT và refresh token, lấy từ mục "Jwt".</summary>
public class JwtOptions
{
    /// <summary>Tên mục cấu hình.</summary>
    public const string Section = "Jwt";

    /// <summary>Bên phát hành token.</summary>
    public string Issuer { get; set; } = "so-tro";

    /// <summary>Bên nhận token.</summary>
    public string Audience { get; set; } = "so-tro";

    /// <summary>Khóa ký, tối thiểu 32 ký tự. Đặt bằng biến môi trường ở production.</summary>
    public string Secret { get; set; } = "";

    /// <summary>Thời hạn access token (phút).</summary>
    public int AccessTokenMinutes { get; set; } = 15;

    /// <summary>Thời hạn refresh token (ngày).</summary>
    public int RefreshTokenDays { get; set; } = 30;
}
