using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Google.Apis.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using SoTro.Application.Interfaces.Services;
using SoTro.Application.Options;
using SoTro.Domain.Entities;

namespace SoTro.Infrastructure.Services;

/// <summary>Băm mật khẩu bằng hasher của ASP.NET Core Identity (PBKDF2).</summary>
public class IdentityPasswordHasher : IPasswordHasher
{
    private static readonly PasswordHasher<object> Hasher = new();
    private static readonly Lazy<string> DummyHash = new(() => Hasher.HashPassword(null!, "dummy-password-1"));

    public string Hash(string password) => Hasher.HashPassword(null!, password);

    // Không có hash thì vẫn băm với hash giả, để thời gian phản hồi không lộ tài khoản.
    public bool Verify(string? hash, string password)
    {
        if (hash is null)
        {
            Hasher.VerifyHashedPassword(null!, DummyHash.Value, password);
            return false;
        }
        return Hasher.VerifyHashedPassword(null!, hash, password) != PasswordVerificationResult.Failed;
    }
}

/// <summary>Tạo JWT và mã ngẫu nhiên.</summary>
public class TokenService(IOptions<JwtOptions> options) : ITokenService
{
    private readonly JwtOptions _options = options.Value;

    // JWT chỉ chứa Id và vai trò, ký bằng HMAC-SHA256.
    public (string Token, DateTimeOffset ExpiresAt) CreateAccessToken(User user, DateTimeOffset now)
    {
        var expires = now.AddMinutes(_options.AccessTokenMinutes);
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expires.UtcDateTime,
            Subject = new ClaimsIdentity(
            [
                new Claim("sub", user.Id.ToString()),
                new Claim("role", user.Role.ToString()),
            ]),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Secret)),
                SecurityAlgorithms.HmacSha256),
        };
        return (new JsonWebTokenHandler().CreateToken(descriptor), expires);
    }

    // 32 byte ngẫu nhiên, dạng an toàn để đặt trong URL.
    public string GenerateToken() => Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));

    // SHA-256: database chỉ lưu bản băm của token.
    public string Hash(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}

/// <summary>Chưa gửi email thật: ghi nội dung ra log để dùng khi phát triển. Thay bằng SMTP trước khi chạy production.</summary>
public class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    // Chỉ ghi log, chưa gửi thật.
    public Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct)
    {
        logger.LogInformation("[EMAIL] To: {To} | {Subject}\n{Body}", to, subject, htmlBody);
        return Task.CompletedTask;
    }
}

/// <summary>Kiểm tra Google ID token bằng thư viện của Google.</summary>
public class GoogleTokenVerifier(IOptions<AuthOptions> options) : IGoogleTokenVerifier
{
    // Trả null nếu chưa cấu hình Client ID hoặc token không hợp lệ.
    public async Task<GoogleIdentity?> VerifyAsync(string idToken, CancellationToken ct)
    {
        var clientId = options.Value.GoogleClientId;
        if (string.IsNullOrWhiteSpace(clientId)) return null;

        try
        {
            var payload = await GoogleJsonWebSignature.ValidateAsync(
                idToken, new GoogleJsonWebSignature.ValidationSettings { Audience = [clientId] });
            return new GoogleIdentity(payload.Subject, payload.Email, payload.EmailVerified, payload.Name);
        }
        catch (InvalidJwtException)
        {
            return null;
        }
    }
}
