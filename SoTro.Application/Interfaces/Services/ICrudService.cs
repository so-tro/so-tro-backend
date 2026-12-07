namespace SoTro.Application.Interfaces.Services;

/// <summary>Thao tác trên một bản ghi có sẵn. BaseController gọi qua đây.</summary>
public interface IBaseService<TRequest, TDto>
{
    /// <summary>Sửa bản ghi.</summary>
    Task<TDto> UpdateAsync(Guid id, TRequest request, CancellationToken ct);

    /// <summary>Xóa bản ghi.</summary>
    Task DeleteAsync(Guid id, CancellationToken ct);
}

/// <summary>Bản ghi thuộc về một nhà trọ. PropertyChildController gọi qua đây.</summary>
public interface IPropertyChildService<TRequest, TDto> : IBaseService<TRequest, TDto>
{
    /// <summary>Danh sách của một nhà.</summary>
    Task<IReadOnlyList<TDto>> ListAsync(Guid propertyId, CancellationToken ct);
}

/// <summary>Đủ CRUD cho bản ghi không nằm dưới bản ghi cha. CrudController gọi qua đây.</summary>
public interface ICrudService<TRequest, TDto> : IBaseService<TRequest, TDto>
{
    /// <summary>Toàn bộ bản ghi.</summary>
    Task<IReadOnlyList<TDto>> ListAsync(CancellationToken ct);

    /// <summary>Chi tiết một bản ghi.</summary>
    Task<TDto> GetAsync(Guid id, CancellationToken ct);

    /// <summary>Tạo bản ghi.</summary>
    Task<TDto> CreateAsync(TRequest request, CancellationToken ct);
}
