using SoTro.Domain.Common;
using SoTro.Domain.Enums;

namespace SoTro.Domain.Entities;

/// <summary>Chỉ số một đồng hồ của một phòng trong một kỳ.</summary>
public class MeterReading : AuditableEntity
{
    /// <summary>Khóa chính.</summary>
    public Guid Id { get; set; }

    /// <summary>Chủ trọ sở hữu.</summary>
    public Guid OwnerId { get; set; }

    /// <summary>Phòng được chốt số.</summary>
    public Guid RoomId { get; set; }

    /// <summary>Ngày 1 của tháng tính tiền.</summary>
    public DateOnly Period { get; set; }

    /// <summary>Điện hay nước.</summary>
    public MeterKind Kind { get; set; }

    /// <summary>Số đầu kỳ.</summary>
    public decimal PreviousValue { get; set; }

    /// <summary>Số cuối kỳ.</summary>
    public decimal CurrentValue { get; set; }

    /// <summary>Số đã dùng trong kỳ.</summary>
    public decimal Consumption { get; set; }

    /// <summary>Số cuối của đồng hồ cũ. Null là không thay đồng hồ.</summary>
    public decimal? OldMeterFinal { get; set; }

    /// <summary>Số đầu của đồng hồ mới. Null là không thay đồng hồ.</summary>
    public decimal? NewMeterStart { get; set; }

    /// <summary>Ghi chú, ví dụ ngày thay đồng hồ.</summary>
    public string? Note { get; set; }

    /// <summary>Phòng được chốt số.</summary>
    public Room Room { get; set; } = null!;

    /// <summary>
    /// Tính lại số đã dùng. Thay đồng hồ thì cộng phần chạy trên đồng hồ cũ và đồng hồ mới.
    /// Trả false nếu các số không hợp lý (số sau nhỏ hơn số trước).
    /// </summary>
    public bool TryCalculate()
    {
        var onOldMeter = OldMeterFinal is { } final ? final - PreviousValue : 0;
        var onCurrentMeter = CurrentValue - (OldMeterFinal is null ? PreviousValue : NewMeterStart ?? 0);
        if (onOldMeter < 0 || onCurrentMeter < 0) return false;

        Consumption = onOldMeter + onCurrentMeter;
        return true;
    }
}
