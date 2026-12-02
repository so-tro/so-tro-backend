using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SoTro.Application.DTOs.Auth;
using SoTro.Application.Interfaces.Services;

namespace SoTro.Api.Controllers;

/// <summary>Đăng ký, đăng nhập, phiên và mật khẩu. Refresh token nằm trong cookie httpOnly.</summary>
[ApiController]
[Route("api/v1/auth")]
[EnableRateLimiting("auth")]
public class AuthController(IAuthService auth, IWebHostEnvironment env) : ControllerBase
{
    private const string RefreshCookie = "refresh_token";
    private const string CookiePath = "/api/v1/auth";

    /// <summary>Đăng ký tài khoản chủ trọ, gửi email xác thực.</summary>
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
    {
        await auth.RegisterAsync(request, ct);
        return Accepted();
    }

    /// <summary>Đăng nhập bằng email hoặc số điện thoại.</summary>
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken ct) =>
        Respond(await auth.LoginAsync(request, ClientIp, ct));

    /// <summary>Đăng nhập bằng Google ID token.</summary>
    [HttpPost("google")]
    public async Task<ActionResult<AuthResponse>> Google(GoogleLoginRequest request, CancellationToken ct) =>
        Respond(await auth.GoogleLoginAsync(request, ClientIp, ct));

    /// <summary>Làm mới phiên bằng refresh token trong cookie.</summary>
    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponse>> Refresh(CancellationToken ct)
    {
        try
        {
            return Respond(await auth.RefreshAsync(Request.Cookies[RefreshCookie], ClientIp, ct));
        }
        catch
        {
            DeleteCookie();
            throw;
        }
    }

    /// <summary>Đăng xuất, thu hồi refresh token.</summary>
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await auth.LogoutAsync(Request.Cookies[RefreshCookie], ct);
        DeleteCookie();
        return NoContent();
    }

    /// <summary>Xác thực email bằng mã trong link.</summary>
    [HttpPost("verify-email")]
    public async Task<IActionResult> VerifyEmail(VerifyEmailRequest request, CancellationToken ct)
    {
        await auth.VerifyEmailAsync(request.Token, ct);
        return NoContent();
    }

    /// <summary>Gửi lại email xác thực.</summary>
    [HttpPost("resend-verification")]
    public async Task<IActionResult> ResendVerification(EmailRequest request, CancellationToken ct)
    {
        await auth.ResendVerificationAsync(request.Email, ct);
        return NoContent();
    }

    /// <summary>Gửi email đặt lại mật khẩu.</summary>
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(EmailRequest request, CancellationToken ct)
    {
        await auth.ForgotPasswordAsync(request.Email, ct);
        return NoContent();
    }

    /// <summary>Đặt lại mật khẩu bằng mã trong link.</summary>
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken ct)
    {
        await auth.ResetPasswordAsync(request, ct);
        return NoContent();
    }

    /// <summary>Đổi mật khẩu, trả phiên mới.</summary>
    [Authorize]
    [HttpPost("change-password")]
    public async Task<ActionResult<AuthResponse>> ChangePassword(ChangePasswordRequest request, CancellationToken ct) =>
        Respond(await auth.ChangePasswordAsync(CurrentUserId, request, ClientIp, ct));

    /// <summary>Thông tin tài khoản đang đăng nhập.</summary>
    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> Me(CancellationToken ct) =>
        await auth.GetCurrentUserAsync(CurrentUserId, ct);

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue("sub")!);

    private System.Net.IPAddress? ClientIp => HttpContext.Connection.RemoteIpAddress;

    private ActionResult<AuthResponse> Respond(AuthSession session)
    {
        Response.Cookies.Append(RefreshCookie, session.RefreshToken, CookieOptions(session.RefreshTokenExpiresAt));
        return session.ToResponse();
    }

    private void DeleteCookie() => Response.Cookies.Delete(RefreshCookie, CookieOptions(null));

    private CookieOptions CookieOptions(DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        Secure = !env.IsDevelopment(),
        SameSite = SameSiteMode.Lax,
        Path = CookiePath,
        Expires = expires,
    };
}
