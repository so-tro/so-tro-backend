using Microsoft.EntityFrameworkCore;
using SoTro.Application.Interfaces.Services;
using SoTro.Domain.Common;
using SoTro.Domain.Entities;

namespace SoTro.Infrastructure.Data;

/// <summary>DbContext của ứng dụng, mỗi DbSet ứng với một bảng.</summary>
public class AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUser currentUser)
    : DbContext(options), SoTro.Application.Interfaces.Repositories.IUnitOfWork, IOwnerScope
{
    // Chủ trọ mà request không đăng nhập (webhook) được phép đại diện, sau khi đã xác thực bằng khóa.
    private Guid? _actAsOwner;

    // Chưa đăng nhập thì là Guid.Empty, không khớp chủ trọ nào nên không đọc được gì.
    private Guid CurrentOwnerId => _actAsOwner ?? currentUser.UserId ?? Guid.Empty;

    // Chỉ gọi sau khi đã xác thực khóa của chủ trọ đó.
    public void ActAs(Guid ownerId) => _actAsOwner = ownerId;

    // Tài khoản
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<UserToken> UserTokens => Set<UserToken>();
    public DbSet<LoginEvent> LoginEvents => Set<LoginEvent>();

    // Quản trị
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    // Nhà trọ
    public DbSet<Property> Properties => Set<Property>();
    public DbSet<Room> Rooms => Set<Room>();

    // Khách thuê
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Lease> Leases => Set<Lease>();

    // Giá và nhận tiền
    public DbSet<BankAccount> BankAccounts => Set<BankAccount>();
    public DbSet<PricingConfig> PricingConfigs => Set<PricingConfig>();
    public DbSet<ServiceFee> ServiceFees => Set<ServiceFee>();
    public DbSet<TariffSchedule> TariffSchedules => Set<TariffSchedule>();
    public DbSet<TariffTier> TariffTiers => Set<TariffTier>();

    // Chốt số
    public DbSet<MeterReading> MeterReadings => Set<MeterReading>();

    // Hóa đơn
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();
    public DbSet<Payment> Payments => Set<Payment>();

    // Đối soát chuyển khoản
    public DbSet<BankFeedIntegration> BankFeedIntegrations => Set<BankFeedIntegration>();
    public DbSet<BankTransaction> BankTransactions => Set<BankTransaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        modelBuilder.ApplyConventions();

        // Tách dữ liệu giữa các chủ trọ. Mỗi entity nghiệp vụ mới có OwnerId phải thêm filter ở đây.
        modelBuilder.Entity<Property>().HasQueryFilter(property => property.OwnerId == CurrentOwnerId);
        modelBuilder.Entity<Room>().HasQueryFilter(room => room.OwnerId == CurrentOwnerId);
        modelBuilder.Entity<Tenant>().HasQueryFilter(tenant => tenant.OwnerId == CurrentOwnerId);
        modelBuilder.Entity<Lease>().HasQueryFilter(lease => lease.OwnerId == CurrentOwnerId);
        modelBuilder.Entity<BankAccount>().HasQueryFilter(account => account.OwnerId == CurrentOwnerId);
        modelBuilder.Entity<PricingConfig>().HasQueryFilter(config => config.OwnerId == CurrentOwnerId);
        modelBuilder.Entity<ServiceFee>().HasQueryFilter(fee => fee.OwnerId == CurrentOwnerId);
        modelBuilder.Entity<MeterReading>().HasQueryFilter(reading => reading.OwnerId == CurrentOwnerId);
        modelBuilder.Entity<Invoice>().HasQueryFilter(invoice => invoice.OwnerId == CurrentOwnerId);
        modelBuilder.Entity<InvoiceLine>().HasQueryFilter(line => line.OwnerId == CurrentOwnerId);
        modelBuilder.Entity<Payment>().HasQueryFilter(payment => payment.OwnerId == CurrentOwnerId);
        modelBuilder.Entity<BankFeedIntegration>().HasQueryFilter(integration => integration.OwnerId == CurrentOwnerId);
        modelBuilder.Entity<BankTransaction>().HasQueryFilter(transaction => transaction.OwnerId == CurrentOwnerId);

        modelBuilder.ApplyXmlComments(); // Gọi cuối vì comment của enum phụ thuộc kiểu lưu.
    }

    // Không commit thì transaction tự hoàn tác khi được giải phóng.
    public async Task<T> InTransactionAsync<T>(Func<Task<T>> action, bool commit, CancellationToken ct)
    {
        await using var transaction = await Database.BeginTransactionAsync(ct);
        var result = await action();
        if (commit) await transaction.CommitAsync(ct);
        return result;
    }

    // Gán thời gian tạo, cập nhật trước khi lưu.
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        SetTimestamps();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    // Bản bất đồng bộ của SaveChanges ở trên.
    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        SetTimestamps();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>Tự gán CreatedAt, UpdatedAt trước khi lưu.</summary>
    private void SetTimestamps()
    {
        var now = DateTimeOffset.UtcNow;

        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.UpdatedAt = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property(entity => entity.CreatedAt).IsModified = false;
                entry.Entity.UpdatedAt = now;
            }
        }
    }
}
