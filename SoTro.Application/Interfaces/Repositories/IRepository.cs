using SoTro.Domain.Common;

namespace SoTro.Application.Interfaces.Repositories;

/// <summary>Thao tác CRUD chung. Query filter của AppDbContext vẫn áp dụng.</summary>
public interface IRepository<TEntity> where TEntity : class, IEntity
{
    /// <summary>Toàn bộ bản ghi đọc được, chỉ để xem.</summary>
    Task<List<TEntity>> ListAsync(CancellationToken ct);

    /// <summary>Tìm theo Id để xem hoặc sửa. Null nếu không có hoặc không được phép đọc.</summary>
    Task<TEntity?> GetByIdAsync(Guid id, CancellationToken ct);

    /// <summary>Thêm bản ghi (chưa lưu).</summary>
    void Add(TEntity entity);

    /// <summary>Xóa bản ghi (chưa lưu).</summary>
    void Remove(TEntity entity);
}
