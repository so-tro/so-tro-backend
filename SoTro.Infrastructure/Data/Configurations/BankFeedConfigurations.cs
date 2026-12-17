using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SoTro.Domain.Entities;

namespace SoTro.Infrastructure.Data.Configurations;

/// <summary>Cấu hình bảng bank_feed_integrations.</summary>
public class BankFeedIntegrationConfiguration : IEntityTypeConfiguration<BankFeedIntegration>
{
    /// <summary>Khai báo độ dài, quan hệ và index.</summary>
    public void Configure(EntityTypeBuilder<BankFeedIntegration> builder)
    {
        builder.Property(integration => integration.SecretHash).HasMaxLength(64);

        // Mỗi chủ trọ một kết nối.
        builder.HasIndex(integration => integration.OwnerId).IsUnique();
        builder.HasOne<User>().WithMany().HasForeignKey(integration => integration.OwnerId);
    }
}

/// <summary>Cấu hình bảng bank_transactions.</summary>
public class BankTransactionConfiguration : IEntityTypeConfiguration<BankTransaction>
{
    /// <summary>Khai báo độ dài, quan hệ và index.</summary>
    public void Configure(EntityTypeBuilder<BankTransaction> builder)
    {
        builder.Property(transaction => transaction.ExternalId).HasMaxLength(100);
        builder.Property(transaction => transaction.AccountNumber).HasMaxLength(30);
        builder.Property(transaction => transaction.Content).HasMaxLength(500);
        builder.Property(transaction => transaction.RawPayload).HasMaxLength(4000);

        // Chặn ghi trùng khi nhà cung cấp gửi lại.
        builder.HasIndex(transaction => new { transaction.IntegrationId, transaction.ExternalId }).IsUnique();
        builder.HasIndex(transaction => new { transaction.OwnerId, transaction.Status, transaction.TransferredAt });

        builder.HasOne<User>().WithMany().HasForeignKey(transaction => transaction.OwnerId);
        builder.HasOne<BankFeedIntegration>().WithMany().HasForeignKey(transaction => transaction.IntegrationId);
        builder.HasOne<Invoice>().WithMany().HasForeignKey(transaction => transaction.InvoiceId);
    }
}
