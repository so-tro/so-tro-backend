using Microsoft.EntityFrameworkCore;
using SoTro.Application.Interfaces.Repositories;
using SoTro.Domain.Common;
using SoTro.Infrastructure.Data;

namespace SoTro.Infrastructure.Repositories;

/// <summary>Cài đặt CRUD chung bằng EF Core.</summary>
public abstract class BaseRepository<TEntity>(AppDbContext db) : IRepository<TEntity>
    where TEntity : class, IEntity
{
    /// <summary>DbContext cho các truy vấn riêng của lớp con.</summary>
    protected AppDbContext Db { get; } = db;

    /// <summary>Truy vấn gốc. Ghi đè khi cần Include dữ liệu liên quan.</summary>
    protected virtual IQueryable<TEntity> Query => Db.Set<TEntity>();

    // Không theo dõi thay đổi vì chỉ để đọc.
    public virtual Task<List<TEntity>> ListAsync(CancellationToken ct) => Query.AsNoTracking().ToListAsync(ct);

    // Có theo dõi thay đổi, dùng được để sửa.
    public Task<TEntity?> GetByIdAsync(Guid id, CancellationToken ct) =>
        Query.FirstOrDefaultAsync(entity => entity.Id == id, ct);

    public void Add(TEntity entity) => Db.Set<TEntity>().Add(entity);

    public void Remove(TEntity entity) => Db.Set<TEntity>().Remove(entity);
}
