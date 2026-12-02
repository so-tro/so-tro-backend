namespace SoTro.Application.DTOs.Auth;

/// <summary>Thông tin tài khoản trả về cho client.</summary>
public record UserDto(
    Guid Id, string? Email, string? Phone, string FullName, string Role, bool EmailConfirmed);

/// <summary>Phần trả về trong body khi đăng nhập hoặc làm mới phiên.</summary>
public record AuthResponse(string AccessToken, DateTimeOffset AccessTokenExpiresAt, UserDto User);

/// <summary>Phiên đăng nhập do service tạo. Refresh token chỉ được đặt vào cookie, không vào body.</summary>
public record AuthSession(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt,
    UserDto User)
{
    /// <summary>Phần gửi trong body.</summary>
    public AuthResponse ToResponse() => new(AccessToken, AccessTokenExpiresAt, User);
}
