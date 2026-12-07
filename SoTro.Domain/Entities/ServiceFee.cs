using SoTro.Domain.Common;
using SoTro.Domain.Enums;

namespace SoTro.Domain.Entities;

/// <summary>Khoản phí dịch vụ của một nhà trọ, ví dụ wifi, rác, gửi xe.</summary>
public class ServiceFee : AuditableEntity, IEntity
{
    /// <summary>Khóa chính.</summary>
    public Guid Id { get; set; }

    /// <summary>Chủ trọ sở hữu.</summary>
    public Guid OwnerId { get; set; }

    /// <summary>Nhà trọ áp dụng.</summary>
    public Guid PropertyId { get; set; }

    /// <summary>Tên khoản phí.</summary>
    public string Name { get; set; } = null!;

    /// <summary>Cách tính.</summary>
    public FeeType FeeType { get; set; }

    /// <summary>Đơn giá mỗi tháng (đồng).</summary>
    public long Amount { get; set; }

    /// <summary>Nhà trọ áp dụng.</summary>
    public Property Property { get; set; } = null!;
}
