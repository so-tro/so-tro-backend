using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SoTro.Application.DTOs.Rooms;
using SoTro.Application.Interfaces.Services;

namespace SoTro.Api.Controllers;

/// <summary>Khách trả phòng.</summary>
[ApiController]
[Route("api/v1/tenants/{id:guid}/checkout")]
[Authorize(Roles = "Owner")]
public class CheckoutController(ICheckoutService checkout) : ControllerBase
{
    /// <summary>Xem trước hóa đơn cuối và tiền cọc.</summary>
    [HttpPost("preview")]
    public async Task<ActionResult<CheckoutResultDto>> Preview(
        Guid id, CheckoutRequest request, CancellationToken ct) =>
        await checkout.PreviewAsync(id, request, ct);

    /// <summary>Xác nhận trả phòng.</summary>
    [HttpPost]
    public async Task<ActionResult<CheckoutResultDto>> Confirm(
        Guid id, CheckoutRequest request, CancellationToken ct) =>
        await checkout.CheckoutAsync(id, request, ct);
}
