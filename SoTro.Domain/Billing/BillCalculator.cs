using SoTro.Domain.Entities;
using SoTro.Domain.Enums;

namespace SoTro.Domain.Billing;

/// <summary>Dữ liệu để tính tiền một phòng trong một tháng.</summary>
public record BillInput(
    PricingConfig Pricing,
    IReadOnlyCollection<TariffTier> Tiers,
    IReadOnlyCollection<ServiceFee> Fees,
    long Rent,
    int Occupants,
    decimal ElectricityKwh,
    decimal WaterCubicMeters);

/// <summary>Một dòng tiền. UnitPrice null khi dòng không có một đơn giá chung, ví dụ điện bậc thang.</summary>
public record BillLine(BillLineKind Kind, string Name, decimal Quantity, string Unit, long? UnitPrice, long Amount);

/// <summary>Các dòng tiền và tổng phải trả.</summary>
public record Bill(IReadOnlyList<BillLine> Lines, long Total);

/// <summary>
/// Quy tắc tính tiền theo mục 3 của đặc tả. Chỉ tính toán, không đọc database.
/// Hiện tính tròn tháng và chưa thu phí gửi xe.
/// </summary>
public static class BillCalculator
{
    public static Bill Calculate(BillInput input)
    {
        var lines = new List<BillLine> { new(BillLineKind.Rent, "Tiền phòng", 1, "tháng", input.Rent, input.Rent) };

        lines.AddRange(Electricity(input));
        lines.Add(Water(input));
        lines.AddRange(input.Fees.Select(fee => Service(fee, input.Occupants)));

        var total = lines.Sum(line => line.Amount);
        if (input.Pricing.RoundToThousand) total = RoundDong(total / 1000m) * 1000;
        return new Bill(lines, total);
    }

    /// <summary>Tiền điện bậc thang chưa VAT: phần kWh rơi vào bậc nào nhân đơn giá bậc đó.</summary>
    public static decimal TieredAmount(decimal kwh, IEnumerable<TariffTier> tiers)
    {
        decimal amount = 0, from = 0;
        foreach (var tier in tiers.OrderBy(tier => tier.TierNo))
        {
            var upTo = tier.UpToKwh ?? decimal.MaxValue;
            if (kwh <= from) break;
            amount += (Math.Min(kwh, upTo) - from) * tier.UnitPrice;
            from = upTo;
        }
        return amount;
    }

    // ---- Từng khoản ----

    // VAT tách thành dòng riêng để khách thấy rõ.
    private static IEnumerable<BillLine> Electricity(BillInput input)
    {
        var pricing = input.Pricing;
        var tiered = pricing.ElectricityMode == ElectricityMode.Tiered;
        var amount = RoundDong(tiered
            ? TieredAmount(input.ElectricityKwh, input.Tiers)
            : input.ElectricityKwh * pricing.ElectricityPrice);

        yield return new(BillLineKind.Electricity, tiered ? "Tiền điện (bậc thang)" : "Tiền điện", input.ElectricityKwh, "kWh",
            tiered ? null : pricing.ElectricityPrice, amount);

        if (pricing.VatPercent > 0)
            yield return new(BillLineKind.Electricity, $"VAT điện {pricing.VatPercent:0.##}%", 1, "lần", null,
                RoundDong(amount * pricing.VatPercent / 100));
    }

    private static BillLine Water(BillInput input)
    {
        var pricing = input.Pricing;
        var (quantity, unit) = pricing.WaterMode switch
        {
            WaterMode.PerCubicMeter => (Math.Max(input.WaterCubicMeters, pricing.WaterMinimum), "m³"),
            WaterMode.PerPerson => (input.Occupants, "người"),
            _ => (1m, "phòng"),
        };
        return new(BillLineKind.Water, "Tiền nước", quantity, unit, pricing.WaterPrice, RoundDong(quantity * pricing.WaterPrice));
    }

    // Phí gửi xe đang miễn phí vì chưa lưu số xe của phòng.
    private static BillLine Service(ServiceFee fee, int occupants)
    {
        var (quantity, unit) = fee.FeeType switch
        {
            FeeType.PerPerson => (occupants, "người"),
            FeeType.PerVehicle => (0, "xe"),
            _ => (1, "phòng"),
        };
        return new(BillLineKind.Service, fee.Name, quantity, unit, fee.Amount, quantity * fee.Amount);
    }

    // Làm tròn đến 1 đồng, đúng nửa thì làm tròn lên.
    private static long RoundDong(decimal value) => (long)Math.Round(value, 0, MidpointRounding.AwayFromZero);
}
