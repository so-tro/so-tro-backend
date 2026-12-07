using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SoTro.Application.DTOs.Readings;
using SoTro.Application.Interfaces.Services;

namespace SoTro.Api.Controllers;

/// <summary>Chốt số điện nước của từng nhà.</summary>
[ApiController]
[Route("api/v1/properties/{propertyId:guid}/readings")]
[Authorize(Roles = "Owner")]
public class ReadingsController(IReadingService readings) : ControllerBase
{
    /// <summary>Bảng chốt số của một kỳ, ví dụ ?period=2026-12-01.</summary>
    [HttpGet]
    public async Task<ActionResult<ReadingSheetDto>> Get(Guid propertyId, DateOnly period, CancellationToken ct) =>
        await readings.GetSheetAsync(propertyId, period, ct);

    /// <summary>Lưu số của nhiều phòng.</summary>
    [HttpPut]
    public async Task<ActionResult<ReadingSheetDto>> Save(
        Guid propertyId, SaveReadingsRequest request, CancellationToken ct) =>
        await readings.SaveAsync(propertyId, request, ct);
}
