using SoTro.Domain.Entities;

namespace SoTro.Application.Interfaces.Services;

/// <summary>Băm và kiểm tra mật khẩu.</summary>
public interface IPasswordHasher
{
    /// <summary>Băm mật khẩu.</summary>
    string Hash(string password);

    /// <summary>
    /// Kiểm tra mật khẩu. Hash null (không có tài khoản hoặc chỉ dùng Google) vẫn tốn thời gian như thật
    /// rồi trả false, để không lộ tài khoản có tồn tại hay không.
    /// </summary>
    bool Verify(string? hash, string password);
}

/// <summary>Tạo access token và mã ngẫu nhiên.</summary>
public interface ITokenService
{
    /// <summary>Tạo JWT access token cho tài khoản.</summary>
    (string Token, DateTimeOffset ExpiresAt) CreateAccessToken(User user, DateTimeOffset now);

    /// <summary>Sinh mã ngẫu nhiên 256 bit, dạng base64url.</summary>
    string GenerateToken();

    /// <summary>Băm mã để lưu và tra cứu (SHA-256, hex).</summary>
    string Hash(string token);
}

/// <summary>Gửi email.</summary>
public interface IEmailSender
{
    /// <summary>Gửi một email HTML.</summary>
    Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct);
}

/// <summary>Thông tin đã xác minh từ Google ID token.</summary>
public record GoogleIdentity(string Subject, string Email, bool EmailVerified, string? Name);

/// <summary>Kiểm tra Google ID token.</summary>
public interface IGoogleTokenVerifier
{
    /// <summary>Trả về thông tin trong token, hoặc null nếu token sai, hết hạn hoặc chưa bật Google.</summary>
    Task<GoogleIdentity?> VerifyAsync(string idToken, CancellationToken ct);
}
