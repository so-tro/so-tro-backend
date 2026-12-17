using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SoTro.Domain.Entities;

namespace SoTro.Infrastructure.Data.Configurations;

/// <summary>Cấu hình bảng invoices.</summary>
public class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    /// <summary>Khai báo độ dài, quan hệ và index.</summary>
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.Property(invoice => invoice.RoomCode).HasMaxLength(20);
        builder.Property(invoice => invoice.TenantName).HasMaxLength(100);
        builder.Property(invoice => invoice.Code).HasMaxLength(25);
        builder.Property(invoice => invoice.PublicToken).HasMaxLength(32);
        builder.Property(invoice => invoice.PropertyName).HasMaxLength(100);
        builder.Property(invoice => invoice.BankBin).HasMaxLength(6);
        builder.Property(invoice => invoice.BankName).HasMaxLength(100);
        builder.Property(invoice => invoice.AccountNumber).HasMaxLength(30);
        builder.Property(invoice => invoice.AccountName).HasMaxLength(100);
        builder.Property(invoice => invoice.VoidReason).HasMaxLength(200);

        // Mỗi phòng chỉ một hóa đơn còn hiệu lực cho mỗi kỳ.
        builder.HasIndex(invoice => new { invoice.RoomId, invoice.Period }).IsUnique().HasFilter("status <> 'Void'");
        builder.HasIndex(invoice => invoice.Code).IsUnique();
        builder.HasIndex(invoice => invoice.PublicToken).IsUnique();
        builder.HasIndex(invoice => new { invoice.OwnerId, invoice.PropertyId, invoice.Period });

        builder.HasOne<User>().WithMany().HasForeignKey(invoice => invoice.OwnerId);
        builder.HasOne<Property>().WithMany().HasForeignKey(invoice => invoice.PropertyId);
        builder.HasOne<Room>().WithMany().HasForeignKey(invoice => invoice.RoomId);
        builder.HasMany(invoice => invoice.Lines).WithOne().HasForeignKey(line => line.InvoiceId);
        builder.HasMany(invoice => invoice.Payments).WithOne().HasForeignKey(payment => payment.InvoiceId);
        builder.HasOne<Lease>().WithMany().HasForeignKey(invoice => invoice.LeaseId);
        builder.HasOne<Invoice>().WithMany().HasForeignKey(invoice => invoice.CarriedToInvoiceId);
    }
}

/// <summary>Cấu hình bảng payments.</summary>
public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    /// <summary>Khai báo độ dài và quan hệ.</summary>
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.Property(payment => payment.Note).HasMaxLength(200);
        builder.Property(payment => payment.VoidReason).HasMaxLength(200);
        builder.HasOne<User>().WithMany().HasForeignKey(payment => payment.OwnerId);
        builder.HasOne<BankTransaction>().WithMany().HasForeignKey(payment => payment.BankTransactionId);
    }
}

/// <summary>Cấu hình bảng invoice_lines.</summary>
public class InvoiceLineConfiguration : IEntityTypeConfiguration<InvoiceLine>
{
    /// <summary>Khai báo độ dài và độ chính xác.</summary>
    public void Configure(EntityTypeBuilder<InvoiceLine> builder)
    {
        builder.Property(line => line.Name).HasMaxLength(100);
        builder.Property(line => line.Unit).HasMaxLength(20);
        builder.Property(line => line.Note).HasMaxLength(200);
        builder.Property(line => line.Quantity).HasPrecision(12, 2);
        builder.HasOne<User>().WithMany().HasForeignKey(line => line.OwnerId);
    }
}
