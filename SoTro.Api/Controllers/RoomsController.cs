using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SoTro.Application.DTOs.Rooms;
using SoTro.Application.Interfaces.Services;

namespace SoTro.Api.Controllers;

/// <summary>Phòng và khách thuê của chủ trọ đang đăng nhập.</summary>
[ApiController]
[Route("api/v1")]
[Authorize(Roles = "Owner")]
public class RoomsController(IRoomService rooms) : ControllerBase
{
    // ---- Phòng ----

    /// <summary>Danh sách phòng của một nhà.</summary>
    [HttpGet("properties/{propertyId:guid}/rooms")]
    public async Task<ActionResult<IReadOnlyList<RoomDto>>> List(Guid propertyId, CancellationToken ct) =>
        Ok(await rooms.ListAsync(propertyId, ct));

    /// <summary>Thêm một phòng.</summary>
    [HttpPost("properties/{propertyId:guid}/rooms")]
    public async Task<ActionResult<RoomDto>> Create(Guid propertyId, RoomRequest request, CancellationToken ct) =>
        await rooms.CreateAsync(propertyId, request, ct);

    /// <summary>Tạo phòng hàng loạt theo tầng.</summary>
    [HttpPost("properties/{propertyId:guid}/rooms/bulk")]
    public async Task<ActionResult<BulkRoomResult>> CreateBulk(
        Guid propertyId, BulkRoomRequest request, CancellationToken ct) =>
        await rooms.CreateBulkAsync(propertyId, request, ct);

    /// <summary>Sửa phòng.</summary>
    [HttpPut("rooms/{id:guid}")]
    public async Task<ActionResult<RoomDto>> Update(Guid id, RoomRequest request, CancellationToken ct) =>
        await rooms.UpdateAsync(id, request, ct);

    /// <summary>Xóa phòng chưa từng cho thuê.</summary>
    [HttpDelete("rooms/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await rooms.DeleteAsync(id, ct);
        return NoContent();
    }

    // ---- Khách thuê ----

    /// <summary>Khách nhận phòng.</summary>
    [HttpPost("rooms/{id:guid}/tenants")]
    public async Task<ActionResult<RoomDto>> MoveIn(Guid id, TenancyRequest request, CancellationToken ct) =>
        await rooms.MoveInAsync(id, request, ct);

    /// <summary>Sửa thông tin khách đang thuê.</summary>
    [HttpPut("tenants/{id:guid}")]
    public async Task<ActionResult<RoomDto>> UpdateTenancy(Guid id, TenancyRequest request, CancellationToken ct) =>
        await rooms.UpdateTenancyAsync(id, request, ct);

    /// <summary>Khách trả phòng.</summary>
    [HttpPost("tenants/{id:guid}/checkout")]
    public async Task<IActionResult> Checkout(Guid id, CheckoutRequest request, CancellationToken ct)
    {
        await rooms.CheckoutAsync(id, request, ct);
        return NoContent();
    }
}
