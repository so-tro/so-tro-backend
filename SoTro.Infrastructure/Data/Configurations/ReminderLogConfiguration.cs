using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SoTro.Domain.Entities;

namespace SoTro.Infrastructure.Data.Configurations;

/// <summary>Cấu hình bảng reminder_logs.</summary>
public class ReminderLogConfiguration : IEntityTypeConfiguration<ReminderLog>
{
    /// <summary>Khai báo độ dài, quan hệ và index.</summary>
    public void Configure(EntityTypeBuilder<ReminderLog> builder)
    {
        builder.Property(log => log.Message).HasMaxLength(1000);

        builder.HasIndex(log => log.InvoiceId);
        builder.HasOne<User>().WithMany().HasForeignKey(log => log.OwnerId);
        builder.HasOne<Invoice>().WithMany().HasForeignKey(log => log.InvoiceId);
    }
}
