using SoTro.Application.DTOs.Rooms;

namespace SoTro.Application.Interfaces.Services;

/// <summary>Quản lý phòng và khách thuê của chủ trọ đang đăng nhập.</summary>
public interface IRoomService : IPropertyChildService<RoomRequest, RoomDto>
{
    /// <summary>Thêm một phòng.</summary>
    Task<RoomDto> CreateAsync(Guid propertyId, RoomRequest request, CancellationToken ct);

    /// <summary>Tạo phòng hàng loạt theo tầng.</summary>
    Task<BulkRoomResult> CreateBulkAsync(Guid propertyId, BulkRoomRequest request, CancellationToken ct);

    /// <summary>Khách nhận phòng.</summary>
    Task<RoomDto> MoveInAsync(Guid roomId, TenancyRequest request, CancellationToken ct);

    /// <summary>Sửa thông tin khách đang thuê.</summary>
    Task<RoomDto> UpdateTenancyAsync(Guid tenantId, TenancyRequest request, CancellationToken ct);

    /// <summary>Khách trả phòng.</summary>
    Task CheckoutAsync(Guid tenantId, CheckoutRequest request, CancellationToken ct);
}
