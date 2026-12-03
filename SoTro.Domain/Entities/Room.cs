using SoTro.Domain.Common;

namespace SoTro.Domain.Entities;

/// <summary>Phòng trong nhà trọ. Phòng trống hay đang thuê suy ra từ đợt thuê, không lưu.</summary>
public class Room : AuditableEntity, IEntity
{
    /// <summary>Khóa chính.</summary>
    public Guid Id { get; set; }

    /// <summary>Chủ trọ sở hữu.</summary>
    public Guid OwnerId { get; set; }

    /// <summary>Nhà trọ chứa phòng.</summary>
    public Guid PropertyId { get; set; }

    /// <summary>Số hoặc tên phòng, không trùng trong cùng một nhà.</summary>
    public string Code { get; set; } = null!;

    /// <summary>Tầng.</summary>
    public int Floor { get; set; }

    /// <summary>Giá thuê niêm yết mỗi tháng (đồng).</summary>
    public long BaseRent { get; set; }

    /// <summary>Nhà trọ chứa phòng.</summary>
    public Property Property { get; set; } = null!;

    /// <summary>Các đợt thuê của phòng.</summary>
    public ICollection<Lease> Leases { get; set; } = [];
}
