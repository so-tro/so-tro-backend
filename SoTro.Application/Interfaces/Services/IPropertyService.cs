using SoTro.Application.DTOs.Properties;

namespace SoTro.Application.Interfaces.Services;

/// <summary>Quản lý nhà trọ của chủ trọ đang đăng nhập.</summary>
public interface IPropertyService
{
    /// <summary>Danh sách nhà trọ.</summary>
    Task<IReadOnlyList<PropertyDto>> ListAsync(CancellationToken ct);

    /// <summary>Chi tiết một nhà trọ.</summary>
    Task<PropertyDto> GetAsync(Guid id, CancellationToken ct);

    /// <summary>Tạo nhà trọ.</summary>
    Task<PropertyDto> CreateAsync(PropertyRequest request, CancellationToken ct);

    /// <summary>Sửa nhà trọ.</summary>
    Task<PropertyDto> UpdateAsync(Guid id, PropertyRequest request, CancellationToken ct);
}
