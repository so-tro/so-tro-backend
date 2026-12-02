using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SoTro.Domain.Entities;

namespace SoTro.Infrastructure.Data.Configurations;

/// <summary>Cấu hình bảng refresh_tokens.</summary>
public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    /// <summary>Khai báo độ dài, quan hệ và index.</summary>
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.Property(token => token.TokenHash).HasMaxLength(128);
        builder.HasIndex(token => token.TokenHash).IsUnique();

        builder.HasOne(token => token.User)
            .WithMany(user => user.RefreshTokens)
            .HasForeignKey(token => token.UserId);

        builder.HasOne(token => token.ReplacedBy)
            .WithMany()
            .HasForeignKey(token => token.ReplacedById);
    }
}
