namespace SoTro.Application.Interfaces.Services;

/// <summary>Tài khoản đang gọi request hiện tại.</summary>
public interface ICurrentUser
{
    /// <summary>Id tài khoản. Null nếu chưa đăng nhập hoặc không chạy trong request.</summary>
    Guid? UserId { get; }
}
