using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SoTro.Domain.Entities;

namespace SoTro.Infrastructure.Data.Configurations;

/// <summary>Cấu hình bảng users.</summary>
public class UserConfiguration : IEntityTypeConfiguration<User>
{
    /// <summary>Khai báo độ dài, ràng buộc và index.</summary>
    public void Configure(EntityTypeBuilder<User> builder)
    {
        // Tự chuẩn hóa email khi ghi và khi so sánh trong truy vấn.
        builder.Property(user => user.Email)
            .HasMaxLength(254)
            .HasConversion(email => email!.Trim().ToLowerInvariant(), email => email);
        builder.Property(user => user.Phone).HasMaxLength(20);
        builder.Property(user => user.PasswordHash).HasMaxLength(500);
        builder.Property(user => user.GoogleSubject).HasMaxLength(255);
        builder.Property(user => user.SecurityStamp).HasMaxLength(100);
        builder.Property(user => user.FullName).HasMaxLength(100);

        builder.HasIndex(user => user.Email).IsUnique();
        builder.HasIndex(user => user.Phone).IsUnique();
        builder.HasIndex(user => user.GoogleSubject).IsUnique();

        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_users_email_or_phone", "email IS NOT NULL OR phone IS NOT NULL");
            table.HasCheckConstraint("ck_users_email_lowercase", "email = lower(email)");
            table.HasCheckConstraint(
                "ck_users_password_or_google", "password_hash IS NOT NULL OR google_subject IS NOT NULL");
        });
    }
}
