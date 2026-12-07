using System.ComponentModel.DataAnnotations;
using SoTro.Domain.Enums;

namespace SoTro.Application.DTOs.Pricing;

// ---- Tài khoản ngân hàng ----

/// <summary>Thêm hoặc sửa tài khoản nhận tiền.</summary>
public class BankAccountRequest
{
    /// <summary>Mã BIN 6 chữ số của ngân hàng.</summary>
    [Required, RegularExpression("^[0-9]{6}$")]
    public string BankBin { get; set; } = "";

    /// <summary>Tên ngân hàng.</summary>
    [Required, MaxLength(100)]
    public string BankName { get; set; } = "";

    /// <summary>Số tài khoản.</summary>
    [Required, MaxLength(30), RegularExpression("^[0-9A-Za-z]+$")]
    public string AccountNumber { get; set; } = "";

    /// <summary>Tên chủ tài khoản.</summary>
    [Required, MaxLength(100)]
    public string AccountName { get; set; } = "";
}

/// <summary>Tài khoản nhận tiền trả về cho client.</summary>
public record BankAccountDto(Guid Id, string BankBin, string BankName, string AccountNumber, string AccountName);

// ---- Phí dịch vụ ----

/// <summary>Thêm hoặc sửa phí dịch vụ.</summary>
public class ServiceFeeRequest
{
    /// <summary>Tên khoản phí.</summary>
    [Required, MaxLength(100)]
    public string Name { get; set; } = "";

    /// <summary>Cách tính.</summary>
    [EnumDataType(typeof(FeeType))]
    public FeeType FeeType { get; set; }

    /// <summary>Đơn giá mỗi tháng (đồng).</summary>
    [Range(0, 1_000_000_000)]
    public long Amount { get; set; }
}

/// <summary>Phí dịch vụ trả về cho client.</summary>
public record ServiceFeeDto(Guid Id, string Name, FeeType FeeType, long Amount);

// ---- Giá điện nước ----

/// <summary>Lưu cách tính tiền của một nhà.</summary>
public class PricingRequest
{
    /// <summary>Kỳ bắt đầu áp dụng, lấy theo tháng.</summary>
    [Required]
    public DateOnly? EffectiveFrom { get; set; }

    /// <summary>Cách tính điện.</summary>
    [EnumDataType(typeof(ElectricityMode))]
    public ElectricityMode ElectricityMode { get; set; }

    /// <summary>Đơn giá điện khi tính giá phẳng.</summary>
    [Range(0, 1_000_000)]
    public long ElectricityPrice { get; set; }

    /// <summary>Phần trăm VAT tiền điện, 0 là tắt.</summary>
    [Range(0, 100)]
    public decimal VatPercent { get; set; }

    /// <summary>Cách tính nước.</summary>
    [EnumDataType(typeof(WaterMode))]
    public WaterMode WaterMode { get; set; }

    /// <summary>Đơn giá nước.</summary>
    [Range(0, 100_000_000)]
    public long WaterPrice { get; set; }

    /// <summary>Số m³ tối thiểu.</summary>
    [Range(0, 100)]
    public int WaterMinimum { get; set; }

    /// <summary>Ngày hạn thanh toán.</summary>
    [Range(1, 28)]
    public int InvoiceDueDay { get; set; }

    /// <summary>Làm tròn hóa đơn đến 1.000đ.</summary>
    public bool RoundToThousand { get; set; }

    /// <summary>Tài khoản nhận tiền của nhà. Null là chưa chọn.</summary>
    public Guid? BankAccountId { get; set; }
}

/// <summary>Cách tính tiền đã lưu.</summary>
public record PricingConfigDto(
    DateOnly EffectiveFrom, ElectricityMode ElectricityMode, long ElectricityPrice, decimal VatPercent,
    WaterMode WaterMode, long WaterPrice, int WaterMinimum, int InvoiceDueDay, bool RoundToThousand);

/// <summary>Một bậc giá điện.</summary>
public record TariffTierDto(int TierNo, int? UpToKwh, long UnitPrice);

/// <summary>Biểu giá bậc thang đang dùng.</summary>
public record TariffDto(string Name, DateOnly EffectiveFrom, IReadOnlyList<TariffTierDto> Tiers);

/// <summary>Dữ liệu màn cấu hình giá. Config null là nhà chưa lưu giá lần nào.</summary>
public record PricingDto(PricingConfigDto? Config, Guid? BankAccountId, TariffDto? Tariff);
