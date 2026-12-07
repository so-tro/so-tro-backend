using SoTro.Domain.Billing;
using SoTro.Domain.Entities;
using SoTro.Domain.Enums;

namespace SoTro.Tests;

/// <summary>Quy tắc tính tiền. Hàm thuần nên không cần database.</summary>
public class BillCalculatorTests
{
    // Biểu giá EVN 5 bậc, mục 3.2 của đặc tả.
    private static readonly TariffTier[] Tiers =
    [
        Tier(1, 100, 1901), Tier(2, 200, 2289), Tier(3, 400, 2894), Tier(4, 700, 3456), Tier(5, null, 3844),
    ];

    [Theory]
    [InlineData(0, 0)]
    [InlineData(50, 95_050)]
    [InlineData(100, 190_100)]
    [InlineData(101, 192_389)]
    [InlineData(300, 708_400)]      // Ví dụ bắt buộc của đặc tả.
    [InlineData(800, 2_419_000)]    // Vượt bậc cuối.
    public void Tiered_electricity_is_progressive(int kwh, long expected) =>
        Assert.Equal(expected, BillCalculator.TieredAmount(kwh, Tiers));

    [Fact]
    public void Flat_bill_adds_rent_electricity_and_water()
    {
        var bill = Calculate(Pricing(), kwh: 120, water: 5);

        Assert.Equal(new long[] { 3_000_000, 480_000, 90_000 }, bill.Lines.Select(line => line.Amount));
        Assert.Equal(3_570_000, bill.Total);
    }

    [Fact]
    public void Vat_is_a_separate_line_on_electricity_only()
    {
        var pricing = Pricing();
        pricing.ElectricityMode = ElectricityMode.Tiered;
        pricing.VatPercent = 8;

        var bill = Calculate(pricing, kwh: 300, water: 0);

        Assert.Equal(708_400, bill.Lines[1].Amount);
        Assert.Null(bill.Lines[1].UnitPrice);
        Assert.Equal(56_672, bill.Lines[2].Amount);
    }

    [Theory]
    [InlineData(WaterMode.PerCubicMeter, 0, 2, 36_000)]
    [InlineData(WaterMode.PerCubicMeter, 3, 2, 54_000)]    // Dưới mức tối thiểu.
    [InlineData(WaterMode.PerCubicMeter, 3, 4, 72_000)]
    [InlineData(WaterMode.PerPerson, 0, 2, 54_000)]        // 3 người.
    [InlineData(WaterMode.PerRoom, 0, 2, 18_000)]
    public void Water_follows_the_chosen_mode(WaterMode mode, int minimum, int used, long expected)
    {
        var pricing = Pricing();
        pricing.WaterMode = mode;
        pricing.WaterMinimum = minimum;

        var bill = Calculate(pricing, kwh: 0, water: used, occupants: 3);

        Assert.Equal(expected, bill.Lines.Single(line => line.Name == "Tiền nước").Amount);
    }

    [Fact]
    public void Service_fees_use_occupants_and_parking_is_free()
    {
        var bill = Calculate(Pricing(), kwh: 0, water: 0, occupants: 3, fees:
        [
            Fee("Wifi", FeeType.PerRoom, 100_000),
            Fee("Rác", FeeType.PerPerson, 20_000),
            Fee("Gửi xe", FeeType.PerVehicle, 100_000),
        ]);

        Assert.Equal(new long[] { 100_000, 60_000, 0 }, bill.Lines.TakeLast(3).Select(line => line.Amount));
    }

    [Theory]
    [InlineData(false, 3_000_500, 3_000_500)]
    [InlineData(true, 3_000_499, 3_000_000)]
    [InlineData(true, 3_000_500, 3_001_000)]
    public void Total_is_rounded_to_thousand_only_when_enabled(bool round, long rent, long expected)
    {
        var pricing = Pricing();
        pricing.RoundToThousand = round;

        Assert.Equal(expected, Calculate(pricing, kwh: 0, water: 0, rent: rent).Total);
    }

    [Fact]
    public void Each_line_is_rounded_to_one_dong()
    {
        var pricing = Pricing();
        pricing.ElectricityPrice = 3_333;

        // 1,5 kWh × 3.333 = 4.999,5
        Assert.Equal(5_000, Calculate(pricing, kwh: 1.5m, water: 0).Lines[1].Amount);
    }

    // ---- Hỗ trợ ----

    private static Bill Calculate(PricingConfig pricing, decimal kwh, decimal water, int occupants = 1,
        long rent = 3_000_000, ServiceFee[]? fees = null) =>
        BillCalculator.Calculate(new BillInput(pricing, Tiers, fees ?? [], rent, occupants, kwh, water));

    private static PricingConfig Pricing() => new()
    {
        ElectricityMode = ElectricityMode.Flat, ElectricityPrice = 4_000,
        WaterMode = WaterMode.PerCubicMeter, WaterPrice = 18_000,
    };

    private static ServiceFee Fee(string name, FeeType type, long amount) =>
        new() { Name = name, FeeType = type, Amount = amount };

    private static TariffTier Tier(int no, int? upTo, long price) =>
        new() { TierNo = no, UpToKwh = upTo, UnitPrice = price };
}
