using Microsoft.EntityFrameworkCore;
using SoTro.Domain.Common;
using SoTro.Domain.Entities;

namespace SoTro.Infrastructure.Data;

/// <summary>DbContext của ứng dụng, mỗi DbSet ứng với một bảng.</summary>
public class AppDbContext(DbContextOptions<AppDbContext> options)
    : DbContext(options), SoTro.Application.Interfaces.Repositories.IUnitOfWork
{
    // Tài khoản
    /// <inheritdoc cref="User"/>
    public DbSet<User> Users => Set<User>();
    /// <inheritdoc cref="RefreshToken"/>
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    /// <inheritdoc cref="UserToken"/>
    public DbSet<UserToken> UserTokens => Set<UserToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        modelBuilder.ApplyConventions();
        modelBuilder.ApplyXmlComments(); // Gọi cuối vì comment của enum phụ thuộc kiểu lưu.
    }

    /// <inheritdoc/>
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        SetTimestamps();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    /// <inheritdoc/>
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
