using System.ComponentModel.DataAnnotations;
using SoTro.Domain.Billing;
using SoTro.Domain.Enums;

namespace SoTro.Application.DTOs.Readings;

// ---- Gửi lên ----

/// <summary>Số của một đồng hồ.</summary>
public class ReadingInput
{
    /// <summary>Phòng được chốt số.</summary>
    public Guid RoomId { get; set; }

    /// <summary>Điện hay nước.</summary>
    [EnumDataType(typeof(MeterKind))]
    public MeterKind Kind { get; set; }

    /// <summary>Số đầu kỳ. Chỉ dùng khi phòng chưa có kỳ nào trước đó.</summary>
    [Range(0, 99_999_999)]
    public decimal? PreviousValue { get; set; }

    /// <summary>Số cuối kỳ.</summary>
    [Required, Range(0, 99_999_999)]
    public decimal? CurrentValue { get; set; }

    /// <summary>Số cuối đồng hồ cũ, khi thay đồng hồ.</summary>
    [Range(0, 99_999_999)]
    public decimal? OldMeterFinal { get; set; }

    /// <summary>Số đầu đồng hồ mới, khi thay đồng hồ.</summary>
    [Range(0, 99_999_999)]
    public decimal? NewMeterStart { get; set; }

    /// <summary>Ghi chú.</summary>
    [MaxLength(200)]
    public string? Note { get; set; }
}

/// <summary>Lưu số của nhiều phòng trong một kỳ.</summary>
public class SaveReadingsRequest
{
    /// <summary>Kỳ chốt số, lấy theo tháng.</summary>
    [Required]
    public DateOnly? Period { get; set; }

    /// <summary>Các đồng hồ đã nhập số.</summary>
    [Required]
    public List<ReadingInput> Readings { get; set; } = [];
}

// ---- Trả về ----

/// <summary>Một đồng hồ trong bảng chốt số. CurrentValue null là chưa nhập.</summary>
public record MeterDto(
    decimal? PreviousValue, bool PreviousFromLastPeriod, decimal? CurrentValue, decimal? Consumption,
    decimal? AverageConsumption, decimal? OldMeterFinal, decimal? NewMeterStart, string? Note);

/// <summary>
/// Một phòng trong bảng chốt số. Bill tính theo số đã lưu, null khi chưa tính được.
/// Locked: đã phát hành hóa đơn cho kỳ này nên không sửa được số.
/// </summary>
public record ReadingRowDto(
    Guid RoomId, string RoomCode, string? TenantName, MeterDto Electricity, MeterDto Water, Bill? Bill, bool Locked, Guid? LeaseId);

/// <summary>
/// Bảng chốt số của một nhà trong một kỳ. NeedsWater false là nhà không tính nước theo đồng hồ.
/// BillingNotice khác null là cả nhà chưa tính được tiền, nội dung là lý do.
/// </summary>
public record ReadingSheetDto(
    DateOnly Period, bool NeedsWater, string? BillingNotice, IReadOnlyList<ReadingRowDto> Rooms);
