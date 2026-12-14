using System.Security.Claims;
using SoTro.Application.Interfaces.Services;

namespace SoTro.Api.Auth;

/// <summary>Lấy tài khoản hiện tại từ claim "sub" trong JWT, và thiết bị từ header.</summary>
public class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser, IClientInfo
{
    // Header do client tự khai, chỉ để tham khảo.
    public string? UserAgent => accessor.HttpContext?.Request.Headers.UserAgent.ToString() is { Length: > 0 } value
        ? value
        : null;

    // Null khi chưa đăng nhập hoặc claim không phải Guid.
    public Guid? UserId =>
        Guid.TryParse(accessor.HttpContext?.User.FindFirstValue("sub"), out var id) ? id : null;
}
