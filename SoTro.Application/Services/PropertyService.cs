using SoTro.Application.DTOs.Properties;
using SoTro.Application.Interfaces.Repositories;
using SoTro.Application.Interfaces.Services;
using SoTro.Domain.Entities;
using SoTro.Domain.Exceptions;

namespace SoTro.Application.Services;

/// <summary>Quản lý nhà trọ.</summary>
public class PropertyService(
    IPropertyRepository properties,
    IRoomRepository rooms,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser)
    : CrudService<Property, PropertyRequest, PropertyDto>(properties, unitOfWork), IPropertyService
{
    // ---- Tạo mới ----

    // Chủ sở hữu lấy từ phiên đăng nhập, không nhận từ client.
    public Task<PropertyDto> CreateAsync(PropertyRequest request, CancellationToken ct)
    {
        var ownerId = currentUser.UserId
            ?? throw new AppException(ErrorKind.Unauthorized, "unauthorized", "Phiên đăng nhập không hợp lệ.");

        return CreateAsync(new Property { Id = Guid.NewGuid(), OwnerId = ownerId }, request, ct);
    }

    // ---- Phần riêng của CRUD ----

    // Nhà của người khác cũng rơi vào lỗi này.
    protected override AppException NotFound() =>
        new(ErrorKind.NotFound, "property_not_found", "Không tìm thấy nhà trọ.");

    // Tên không trùng trong cùng chủ trọ; cắt khoảng trắng thừa.
    protected override async Task ApplyAsync(Property property, PropertyRequest request, CancellationToken ct)
    {
        var name = request.Name.Trim();
        if (await properties.NameExistsAsync(name, property.Id, ct))
            throw new AppException(ErrorKind.Conflict, "property_name_taken", "Bạn đã có nhà trọ tên này.");

        property.Name = name;
        property.Province = request.Province.Trim();
        property.Ward = request.Ward.Trim();
        property.AddressLine = request.AddressLine.Trim();
    }

    // Ghép số phòng, đếm một lần cho cả danh sách.
    protected override async Task<IReadOnlyList<PropertyDto>> ToDtosAsync(
        IReadOnlyList<Property> entities, CancellationToken ct)
    {
        var counts = await rooms.CountByPropertyAsync(ct);
        return entities.Select(property =>
        {
            var count = counts.GetValueOrDefault(property.Id) ?? new RoomCount(0, 0);
            return new PropertyDto(property.Id, property.Name, property.Province, property.Ward,
                property.AddressLine, count.Total, count.Occupied);
        }).ToList();
    }
}
