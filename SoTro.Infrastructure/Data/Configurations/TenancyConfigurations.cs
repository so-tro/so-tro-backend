using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SoTro.Domain.Entities;

namespace SoTro.Infrastructure.Data.Configurations;

/// <summary>Cấu hình bảng tenants.</summary>
public class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    /// <summary>Khai báo độ dài, quan hệ và index.</summary>
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.Property(tenant => tenant.FullName).HasMaxLength(100);
        builder.Property(tenant => tenant.Phone).HasMaxLength(20);
        builder.HasIndex(tenant => tenant.OwnerId);
        builder.HasOne<User>().WithMany().HasForeignKey(tenant => tenant.OwnerId);
    }
}

/// <summary>Cấu hình bảng leases.</summary>
public class LeaseConfiguration : IEntityTypeConfiguration<Lease>
{
    /// <summary>Khai báo độ dài, quan hệ, ràng buộc và index.</summary>
    public void Configure(EntityTypeBuilder<Lease> builder)
    {
        builder.Property(lease => lease.CheckoutNote).HasMaxLength(500);

        // Mỗi phòng tối đa một đợt thuê đang hoạt động.
        builder.HasIndex(lease => lease.RoomId)
            .HasDatabaseName("ux_leases_one_active_per_room")
            .HasFilter("end_date IS NULL")
            .IsUnique();
        builder.HasIndex(lease => new { lease.RoomId, lease.StartDate });
        builder.HasIndex(lease => lease.TenantId);
        builder.HasIndex(lease => lease.OwnerId);

        builder.HasOne(lease => lease.Room).WithMany(room => room.Leases).HasForeignKey(lease => lease.RoomId);
        builder.HasOne(lease => lease.Tenant).WithMany().HasForeignKey(lease => lease.TenantId);
        builder.HasOne<User>().WithMany().HasForeignKey(lease => lease.OwnerId);

        builder.ToTable(table => table.HasCheckConstraint(
            "ck_leases_end_after_start", "end_date IS NULL OR end_date >= start_date"));
    }
}
