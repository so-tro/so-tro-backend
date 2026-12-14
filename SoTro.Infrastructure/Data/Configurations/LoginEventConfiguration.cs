using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SoTro.Domain.Entities;

namespace SoTro.Infrastructure.Data.Configurations;

/// <summary>Cấu hình bảng login_events.</summary>
public class LoginEventConfiguration : IEntityTypeConfiguration<LoginEvent>
{
    /// <summary>Khai báo độ dài, khóa ngoại và index theo tài khoản rồi thời gian.</summary>
    public void Configure(EntityTypeBuilder<LoginEvent> builder)
    {
        builder.Property(item => item.UserAgent).HasMaxLength(300);
        builder.HasOne(item => item.User).WithMany().HasForeignKey(item => item.UserId);
        builder.HasIndex(item => new { item.UserId, item.CreatedAt });
    }
}
