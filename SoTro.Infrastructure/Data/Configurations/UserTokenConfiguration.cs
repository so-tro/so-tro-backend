using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SoTro.Domain.Entities;

namespace SoTro.Infrastructure.Data.Configurations;

/// <summary>Cấu hình bảng user_tokens.</summary>
public class UserTokenConfiguration : IEntityTypeConfiguration<UserToken>
{
    /// <summary>Khai báo độ dài, quan hệ và index.</summary>
    public void Configure(EntityTypeBuilder<UserToken> builder)
    {
        builder.Property(token => token.TokenHash).HasMaxLength(128);
        builder.HasIndex(token => token.TokenHash).IsUnique();

        builder.HasOne(token => token.User)
            .WithMany()
            .HasForeignKey(token => token.UserId);
    }
}
