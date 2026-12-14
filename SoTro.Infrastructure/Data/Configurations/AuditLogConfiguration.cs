using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SoTro.Domain.Entities;

namespace SoTro.Infrastructure.Data.Configurations;

/// <summary>Cấu hình bảng audit_logs.</summary>
public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    /// <summary>Khai báo độ dài, khóa ngoại và index theo thời gian.</summary>
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.Property(log => log.Detail).HasMaxLength(500);
        builder.HasOne(log => log.Admin).WithMany().HasForeignKey(log => log.AdminId);
        builder.HasOne(log => log.TargetUser).WithMany().HasForeignKey(log => log.TargetUserId);
        builder.HasIndex(log => log.CreatedAt);
    }
}
