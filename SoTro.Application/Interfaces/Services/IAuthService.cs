using System.Net;
using SoTro.Application.DTOs.Auth;

namespace SoTro.Application.Interfaces.Services;

/// <summary>Đăng ký, đăng nhập, phiên và mật khẩu.</summary>
public interface IAuthService
{
    /// <summary>Đăng ký và gửi email xác thực. Chưa đăng nhập được cho đến khi xác thực.</summary>
    Task RegisterAsync(RegisterRequest request, CancellationToken ct);

    /// <summary>Đăng nhập bằng email hoặc số điện thoại.</summary>
    Task<AuthSession> LoginAsync(LoginRequest request, IPAddress? ip, CancellationToken ct);

    /// <summary>Đăng nhập bằng Google, tạo hoặc liên kết tài khoản nếu cần.</summary>
    Task<AuthSession> GoogleLoginAsync(GoogleLoginRequest request, IPAddress? ip, CancellationToken ct);

    /// <summary>Đổi refresh token cũ lấy phiên mới (xoay vòng).</summary>
    Task<AuthSession> RefreshAsync(string? refreshToken, IPAddress? ip, CancellationToken ct);

    /// <summary>Thu hồi refresh token. Gọi lại nhiều lần không lỗi.</summary>
    Task LogoutAsync(string? refreshToken, CancellationToken ct);

    /// <summary>Xác thực email bằng mã trong link.</summary>
    Task VerifyEmailAsync(string token, CancellationToken ct);

    /// <summary>Gửi lại email xác thực. Không tiết lộ email có tồn tại hay không.</summary>
    Task ResendVerificationAsync(string email, CancellationToken ct);

    /// <summary>Gửi email đặt lại mật khẩu. Không tiết lộ email có tồn tại hay không.</summary>
    Task ForgotPasswordAsync(string email, CancellationToken ct);

    /// <summary>Đặt lại mật khẩu bằng mã trong link, thu hồi mọi phiên.</summary>
    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct);

    /// <summary>Đổi mật khẩu, thu hồi mọi phiên khác và cấp phiên mới.</summary>
    Task<AuthSession> ChangePasswordAsync(
        Guid userId, ChangePasswordRequest request, IPAddress? ip, CancellationToken ct);

    /// <summary>Lấy thông tin tài khoản đang đăng nhập.</summary>
    Task<UserDto> GetCurrentUserAsync(Guid userId, CancellationToken ct);
}
