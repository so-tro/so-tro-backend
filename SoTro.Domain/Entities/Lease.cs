using SoTro.Domain.Common;

namespace SoTro.Domain.Entities;

/// <summary>Một đợt thuê phòng. Chưa có ngày trả là đang thuê.</summary>
public class Lease : AuditableEntity
{
    /// <summary>Khóa chính.</summary>
    public Guid Id { get; set; }

    /// <summary>Chủ trọ quản lý.</summary>
    public Guid OwnerId { get; set; }

    /// <summary>Phòng được thuê.</summary>
    public Guid RoomId { get; set; }

    /// <summary>Người thuê đại diện.</summary>
    public Guid TenantId { get; set; }

    /// <summary>Ngày vào.</summary>
    public DateOnly StartDate { get; set; }

    /// <summary>Ngày trả phòng. Null là đang thuê.</summary>
    public DateOnly? EndDate { get; set; }

    /// <summary>Giá thuê thực tế mỗi tháng (đồng).</summary>
    public long RentAmount { get; set; }

    /// <summary>Tiền cọc đã nhận (đồng).</summary>
    public long DepositAmount { get; set; }

    /// <summary>Số người ở.</summary>
    public int Occupants { get; set; }

    /// <summary>Tiền cọc đã trả lại khi trả phòng (đồng).</summary>
    public long? DepositRefund { get; set; }

    /// <summary>Ghi chú khi trả phòng, ví dụ lý do trừ cọc.</summary>
    public string? CheckoutNote { get; set; }

    /// <summary>Phòng được thuê.</summary>
    public Room Room { get; set; } = null!;

    /// <summary>Người thuê đại diện.</summary>
    public Tenant Tenant { get; set; } = null!;
}
