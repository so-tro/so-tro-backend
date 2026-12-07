using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SoTro.Domain.Entities;

namespace SoTro.Infrastructure.Data.Configurations;

/// <summary>Cấu hình bảng rooms.</summary>
public class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    /// <summary>Khai báo độ dài, quan hệ và index.</summary>
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.Property(room => room.Code).HasMaxLength(20);
        builder.HasIndex(room => new { room.PropertyId, room.Code }).IsUnique();
        builder.HasIndex(room => room.OwnerId);

        builder.HasOne(room => room.Property).WithMany().HasForeignKey(room => room.PropertyId);
        builder.HasOne<User>().WithMany().HasForeignKey(room => room.OwnerId);
    }
}
