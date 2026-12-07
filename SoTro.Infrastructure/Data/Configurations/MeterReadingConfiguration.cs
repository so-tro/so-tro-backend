using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SoTro.Domain.Entities;

namespace SoTro.Infrastructure.Data.Configurations;

/// <summary>Cấu hình bảng meter_readings.</summary>
public class MeterReadingConfiguration : IEntityTypeConfiguration<MeterReading>
{
    /// <summary>Khai báo độ chính xác, quan hệ và index.</summary>
    public void Configure(EntityTypeBuilder<MeterReading> builder)
    {
        builder.Property(reading => reading.PreviousValue).HasPrecision(12, 1);
        builder.Property(reading => reading.CurrentValue).HasPrecision(12, 1);
        builder.Property(reading => reading.Consumption).HasPrecision(12, 1);
        builder.Property(reading => reading.OldMeterFinal).HasPrecision(12, 1);
        builder.Property(reading => reading.NewMeterStart).HasPrecision(12, 1);
        builder.Property(reading => reading.Note).HasMaxLength(200);

        // Mỗi đồng hồ chỉ một số cho mỗi kỳ.
        builder.HasIndex(reading => new { reading.RoomId, reading.Period, reading.Kind }).IsUnique();
        builder.HasIndex(reading => new { reading.OwnerId, reading.Period });

        builder.HasOne(reading => reading.Room).WithMany().HasForeignKey(reading => reading.RoomId);
        builder.HasOne<User>().WithMany().HasForeignKey(reading => reading.OwnerId);
    }
}
