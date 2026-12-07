using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SoTro.Domain.Entities;

namespace SoTro.Infrastructure.Data.Configurations;

/// <summary>Cấu hình bảng properties.</summary>
public class PropertyConfiguration : IEntityTypeConfiguration<Property>
{
    /// <summary>Khai báo độ dài, quan hệ và index.</summary>
    public void Configure(EntityTypeBuilder<Property> builder)
    {
        builder.Property(property => property.Name).HasMaxLength(100);
        builder.Property(property => property.Province).HasMaxLength(100);
        builder.Property(property => property.Ward).HasMaxLength(100);
        builder.Property(property => property.AddressLine).HasMaxLength(200);

        // Index bắt đầu bằng OwnerId nên dùng được luôn cho truy vấn theo chủ trọ.
        builder.HasIndex(property => new { property.OwnerId, property.Name }).IsUnique();

        builder.HasOne(property => property.BankAccount)
            .WithMany()
            .HasForeignKey(property => property.BankAccountId);

        builder.HasOne(property => property.Owner)
            .WithMany()
            .HasForeignKey(property => property.OwnerId);
    }
}
