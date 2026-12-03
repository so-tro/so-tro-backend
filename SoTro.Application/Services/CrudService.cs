using SoTro.Application.Interfaces.Repositories;
using SoTro.Domain.Common;
using SoTro.Domain.Exceptions;

namespace SoTro.Application.Services;

/// <summary>
/// Luồng CRUD chung. Lớp con chỉ khai báo phần riêng: cách gán dữ liệu, đổi sang DTO và các ràng buộc.
/// Interface của lớp con quyết định thao tác nào được mở ra cho controller.
/// </summary>
public abstract class CrudService<TEntity, TRequest, TDto>(
    IRepository<TEntity> repository,
    IUnitOfWork unitOfWork) where TEntity : class, IEntity
{
    /// <summary>Lưu thay đổi, dùng cho thao tác riêng của lớp con.</summary>
    protected IUnitOfWork UnitOfWork { get; } = unitOfWork;

    // ---- Phần lớp con khai báo ----

    /// <summary>Lỗi trả về khi không tìm thấy.</summary>
    protected abstract AppException NotFound();

    /// <summary>Kiểm tra và gán dữ liệu vào entity, dùng cho cả tạo mới lẫn sửa.</summary>
    protected abstract Task ApplyAsync(TEntity entity, TRequest request, CancellationToken ct);

    /// <summary>Đổi danh sách entity sang DTO. Nhận cả danh sách để truy vấn dữ liệu kèm theo một lần.</summary>
    protected abstract Task<IReadOnlyList<TDto>> ToDtosAsync(IReadOnlyList<TEntity> entities, CancellationToken ct);

    /// <summary>Ném lỗi nếu bản ghi không được xóa.</summary>
    protected virtual Task EnsureCanDeleteAsync(TEntity entity, CancellationToken ct) => Task.CompletedTask;

    // ---- Đọc ----

    /// <summary>Toàn bộ bản ghi.</summary>
    public async Task<IReadOnlyList<TDto>> ListAsync(CancellationToken ct) =>
        await ToDtosAsync(await repository.ListAsync(ct), ct);

    /// <summary>Chi tiết một bản ghi.</summary>
    public async Task<TDto> GetAsync(Guid id, CancellationToken ct) =>
        await ToDtoAsync(await FindAsync(id, ct), ct);

    // ---- Ghi ----

    /// <summary>
    /// Lưu entity mới. Lớp con tạo entity (gán chủ sở hữu, bản ghi cha) rồi gọi hàm này.
    /// </summary>
    protected async Task<TDto> CreateAsync(TEntity entity, TRequest request, CancellationToken ct)
    {
        await ApplyAsync(entity, request, ct);
        repository.Add(entity);
        await UnitOfWork.SaveChangesAsync(ct);
        return await ToDtoAsync(entity, ct);
    }

    /// <summary>Sửa bản ghi.</summary>
    public async Task<TDto> UpdateAsync(Guid id, TRequest request, CancellationToken ct)
    {
        var entity = await FindAsync(id, ct);
        await ApplyAsync(entity, request, ct);
        await UnitOfWork.SaveChangesAsync(ct);
        return await ToDtoAsync(entity, ct);
    }

    /// <summary>Xóa bản ghi.</summary>
    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var entity = await FindAsync(id, ct);
        await EnsureCanDeleteAsync(entity, ct);
        repository.Remove(entity);
        await UnitOfWork.SaveChangesAsync(ct);
    }

    // ---- Hỗ trợ ----

    /// <summary>Tìm theo Id. Bản ghi của người khác cũng coi là không có, để không lộ Id đó tồn tại.</summary>
    protected async Task<TEntity> FindAsync(Guid id, CancellationToken ct) =>
        await repository.GetByIdAsync(id, ct) ?? throw NotFound();

    /// <summary>Đổi một entity sang DTO.</summary>
    protected async Task<TDto> ToDtoAsync(TEntity entity, CancellationToken ct) =>
        (await ToDtosAsync([entity], ct))[0];
}
