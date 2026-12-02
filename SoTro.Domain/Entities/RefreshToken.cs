using System.Net;
using SoTro.Domain.Common;

namespace SoTro.Domain.Entities;

/// <summary>Refresh token, chỉ lưu bản băm.</summary>
public class RefreshToken : AuditableEntity
{
    /// <summary>Khóa chính.</summary>
    public Guid Id { get; set; }

    /// <summary>Tài khoản được cấp token.</summary>
    public Guid UserId { get; set; }

    /// <summary>Bản băm của token.</summary>
    public string TokenHash { get; set; } = null!;

    /// <summary>Thời điểm hết hạn.</summary>
    public DateTimeOffset ExpiresAt { get; set; }

    /// <summary>Thời điểm bị thu hồi. Null là chưa thu hồi.</summary>
    public DateTimeOffset? RevokedAt { get; set; }

    /// <summary>Token mới thay cho token này khi làm mới phiên.</summary>
    public Guid? ReplacedById { get; set; }

    /// <summary>Địa chỉ IP lúc cấp token.</summary>
    public IPAddress? CreatedIp { get; set; }

    /// <summary>Tài khoản được cấp token.</summary>
    public User User { get; set; } = null!;

    /// <summary>Token thay thế token này.</summary>
    public RefreshToken? ReplacedBy { get; set; }
}
