using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SoTro.Domain.Entities;

namespace SoTro.Infrastructure.Data.Configurations;

/// <summary>Cấu hình bảng bank_accounts.</summary>
public class BankAccountConfiguration : IEntityTypeConfiguration<BankAccount>
{
    /// <summary>Khai báo độ dài, quan hệ và index.</summary>
    public void Configure(EntityTypeBuilder<BankAccount> builder)
    {
        builder.Property(account => account.BankBin).HasMaxLength(6);
        builder.Property(account => account.BankName).HasMaxLength(100);
        builder.Property(account => account.AccountNumber).HasMaxLength(30);
        builder.Property(account => account.AccountName).HasMaxLength(100);

        builder.HasIndex(account => new { account.OwnerId, account.BankBin, account.AccountNumber }).IsUnique();
        builder.HasOne<User>().WithMany().HasForeignKey(account => account.OwnerId);
    }
}

/// <summary>Cấu hình bảng pricing_configs.</summary>
public class PricingConfigConfiguration : IEntityTypeConfiguration<PricingConfig>
{
    /// <summary>Khai báo quan hệ, ràng buộc và index.</summary>
    public void Configure(EntityTypeBuilder<PricingConfig> builder)
    {
        builder.Property(config => config.VatPercent).HasPrecision(5, 2);
        builder.HasIndex(config => new { config.PropertyId, config.EffectiveFrom }).IsUnique();
        builder.HasIndex(config => config.OwnerId);

        builder.HasOne(config => config.Property).WithMany().HasForeignKey(config => config.PropertyId);
        builder.HasOne<User>().WithMany().HasForeignKey(config => config.OwnerId);

        builder.ToTable(table => table.HasCheckConstraint(
            "ck_pricing_configs_due_day", "invoice_due_day BETWEEN 1 AND 28"));
    }
}

/// <summary>Cấu hình bảng service_fees.</summary>
public class ServiceFeeConfiguration : IEntityTypeConfiguration<ServiceFee>
{
    /// <summary>Khai báo độ dài, quan hệ và index.</summary>
    public void Configure(EntityTypeBuilder<ServiceFee> builder)
    {
        builder.Property(fee => fee.Name).HasMaxLength(100);
        builder.HasIndex(fee => new { fee.PropertyId, fee.Name }).IsUnique();
        builder.HasIndex(fee => fee.OwnerId);

        builder.HasOne(fee => fee.Property).WithMany().HasForeignKey(fee => fee.PropertyId);
        builder.HasOne<User>().WithMany().HasForeignKey(fee => fee.OwnerId);
    }
}

/// <summary>Cấu hình bảng biểu giá điện và nạp sẵn biểu giá EVN.</summary>
public class TariffConfiguration : IEntityTypeConfiguration<TariffSchedule>, IEntityTypeConfiguration<TariffTier>
{
    // Id cố định để migration không đổi mỗi lần chạy.
    private static readonly Guid Evn2026 = new("b1a1c0de-0000-4000-8000-000020261101");

    /// <summary>Biểu giá và dữ liệu nạp sẵn.</summary>
    public void Configure(EntityTypeBuilder<TariffSchedule> builder)
    {
        builder.Property(schedule => schedule.Name).HasMaxLength(100);
        builder.HasIndex(schedule => schedule.EffectiveFrom).IsUnique();

        var created = new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);
        builder.HasData(new TariffSchedule
        {
            Id = Evn2026,
            Name = "EVN sinh hoạt 5 bậc",
            EffectiveFrom = new DateOnly(2026, 11, 1),
            CreatedAt = created,
            UpdatedAt = created,
        });
    }

    /// <summary>Các bậc giá, theo mục 3.2 của đặc tả.</summary>
    public void Configure(EntityTypeBuilder<TariffTier> builder)
    {
        builder.HasIndex(tier => new { tier.ScheduleId, tier.TierNo }).IsUnique();
        builder.HasOne<TariffSchedule>().WithMany(schedule => schedule.Tiers).HasForeignKey(tier => tier.ScheduleId);

        (int? UpTo, long Price)[] tiers = [(100, 1901), (200, 2289), (400, 2894), (700, 3456), (null, 3844)];
        builder.HasData(tiers.Select((tier, index) => new TariffTier
        {
            Id = new Guid($"b1a1c0de-0000-4000-8000-00000000000{index + 1}"),
            ScheduleId = Evn2026,
            TierNo = index + 1,
            UpToKwh = tier.UpTo,
            UnitPrice = tier.Price,
        }));
    }
}
