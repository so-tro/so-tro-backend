using Microsoft.AspNetCore.Mvc;
using SoTro.Api.Controllers.Base;
using SoTro.Application.DTOs.Rooms;
using SoTro.Application.Interfaces.Services;

namespace SoTro.Api.Controllers;

/// <summary>Phòng và khách thuê của chủ trọ đang đăng nhập. Danh sách, sửa, xóa phòng lấy từ base.</summary>
[ResourceName("rooms")]
[Route("api/v1/[controller]")]
public class RoomsController(IRoomService rooms)
    : PropertyChildController<IRoomService, RoomRequest, RoomDto>(rooms)
{
    // ---- Phòng theo nhà ----

    /// <summary>Thêm một phòng.</summary>
    [HttpPost("~/api/v1/properties/{propertyId:guid}/rooms")]
    public async Task<ActionResult<RoomDto>> Create(Guid propertyId, RoomRequest request, CancellationToken ct) =>
        await Service.CreateAsync(propertyId, request, ct);

    /// <summary>Tạo phòng hàng loạt theo tầng.</summary>
    [HttpPost("~/api/v1/properties/{propertyId:guid}/rooms/bulk")]
    public async Task<ActionResult<BulkRoomResult>> CreateBulk(
        Guid propertyId, BulkRoomRequest request, CancellationToken ct) =>
        await Service.CreateBulkAsync(propertyId, request, ct);

    // ---- Khách thuê ----

    /// <summary>Khách nhận phòng.</summary>
    [HttpPost("{id:guid}/tenants")]
    public async Task<ActionResult<RoomDto>> MoveIn(Guid id, TenancyRequest request, CancellationToken ct) =>
        await Service.MoveInAsync(id, request, ct);

    /// <summary>Sửa thông tin khách đang thuê.</summary>
    [HttpPut("~/api/v1/tenants/{id:guid}")]
    public async Task<ActionResult<RoomDto>> UpdateTenancy(Guid id, TenancyRequest request, CancellationToken ct) =>
        await Service.UpdateTenancyAsync(id, request, ct);

    /// <summary>Khách trả phòng.</summary>
    [HttpPost("~/api/v1/tenants/{id:guid}/checkout")]
    public async Task<IActionResult> Checkout(Guid id, CheckoutRequest request, CancellationToken ct)
    {
        await Service.CheckoutAsync(id, request, ct);
        return NoContent();
    }
}
