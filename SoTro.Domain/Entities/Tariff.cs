using SoTro.Domain.Common;

namespace SoTro.Domain.Entities;

/// <summary>Biểu giá điện bậc thang dùng chung cho mọi chủ trọ, có ngày hiệu lực.</summary>
public class TariffSchedule : AuditableEntity
{
    /// <summary>Khóa chính.</summary>
    public Guid Id { get; set; }

    /// <summary>Tên biểu giá.</summary>
    public string Name { get; set; } = null!;

    /// <summary>Ngày bắt đầu hiệu lực.</summary>
    public DateOnly EffectiveFrom { get; set; }

    /// <summary>Các bậc giá.</summary>
    public ICollection<TariffTier> Tiers { get; set; } = [];
}

/// <summary>Một bậc trong biểu giá điện.</summary>
public class TariffTier
{
    /// <summary>Khóa chính.</summary>
    public Guid Id { get; set; }

    /// <summary>Biểu giá chứa bậc này.</summary>
    public Guid ScheduleId { get; set; }

    /// <summary>Số thứ tự bậc, bắt đầu từ 1.</summary>
    public int TierNo { get; set; }

    /// <summary>Số kWh cao nhất của bậc. Null là bậc cuối.</summary>
    public int? UpToKwh { get; set; }

    /// <summary>Đơn giá mỗi kWh, chưa VAT (đồng).</summary>
    public long UnitPrice { get; set; }
}
