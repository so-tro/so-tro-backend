using System.Security.Claims;
using SoTro.Application.Interfaces.Services;

namespace SoTro.Api.Auth;

/// <summary>Lấy tài khoản hiện tại từ claim "sub" trong JWT.</summary>
public class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    // Null khi chưa đăng nhập hoặc claim không phải Guid.
    public Guid? UserId =>
        Guid.TryParse(accessor.HttpContext?.User.FindFirstValue("sub"), out var id) ? id : null;
}
