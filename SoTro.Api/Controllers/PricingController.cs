using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SoTro.Application.DTOs.Pricing;
using SoTro.Application.Interfaces.Services;

namespace SoTro.Api.Controllers;

/// <summary>Giá điện nước của từng nhà. Không phải CRUD nên không dùng base.</summary>
[ApiController]
[Route("api/v1/properties/{propertyId:guid}/tariffs")]
[Authorize(Roles = "Owner")]
public class PricingController(IPricingService pricing) : ControllerBase
{
    /// <summary>Cấu hình giá của nhà.</summary>
    [HttpGet]
    public async Task<ActionResult<PricingDto>> Get(Guid propertyId, CancellationToken ct) =>
        await pricing.GetAsync(propertyId, ct);

    /// <summary>Lưu cấu hình giá.</summary>
    [HttpPut]
    public async Task<ActionResult<PricingDto>> Save(Guid propertyId, PricingRequest request, CancellationToken ct) =>
        await pricing.SaveAsync(propertyId, request, ct);
}
