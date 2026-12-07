using SoTro.Domain.Common;
using SoTro.Domain.Enums;

namespace SoTro.Domain.Entities;

/// <summary>Cách tính tiền của một nhà trọ, áp dụng từ một kỳ. Đổi giá cho kỳ sau thì thêm bản mới.</summary>
public class PricingConfig : AuditableEntity
{
    /// <summary>Khóa chính.</summary>
    public Guid Id { get; set; }

    /// <summary>Chủ trọ sở hữu.</summary>
    public Guid OwnerId { get; set; }

    /// <summary>Nhà trọ áp dụng.</summary>
    public Guid PropertyId { get; set; }

    /// <summary>Ngày đầu của kỳ bắt đầu áp dụng.</summary>
    public DateOnly EffectiveFrom { get; set; }

    /// <summary>Cách tính tiền điện.</summary>
    public ElectricityMode ElectricityMode { get; set; }

    /// <summary>Đơn giá điện mỗi kWh khi tính giá phẳng (đồng).</summary>
    public long ElectricityPrice { get; set; }

    /// <summary>Phần trăm VAT cộng vào tiền điện. 0 là không cộng.</summary>
    public decimal VatPercent { get; set; }

    /// <summary>Cách tính tiền nước.</summary>
    public WaterMode WaterMode { get; set; }

    /// <summary>Đơn giá nước: mỗi m³, mỗi người hoặc mỗi phòng tùy cách tính (đồng).</summary>
    public long WaterPrice { get; set; }

    /// <summary>Số m³ tính tối thiểu khi tính theo m³. 0 là không đặt.</summary>
    public int WaterMinimum { get; set; }

    /// <summary>Ngày hạn thanh toán trong tháng (1 đến 28).</summary>
    public int InvoiceDueDay { get; set; }

    /// <summary>Làm tròn tổng hóa đơn đến 1.000đ.</summary>
    public bool RoundToThousand { get; set; }

    /// <summary>Nhà trọ áp dụng.</summary>
    public Property Property { get; set; } = null!;
}
