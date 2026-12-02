namespace SoTro.Domain.Common;

/// <summary>Entity có thời điểm tạo và cập nhật.</summary>
public abstract class AuditableEntity
{
    /// <summary>Thời điểm tạo (UTC).</summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Thời điểm cập nhật gần nhất (UTC).</summary>
    public DateTimeOffset UpdatedAt { get; set; }
}
