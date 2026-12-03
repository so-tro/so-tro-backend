using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SoTro.Application.DTOs.Properties;
using SoTro.Application.Interfaces.Services;

namespace SoTro.Api.Controllers;

/// <summary>Nhà trọ của chủ trọ đang đăng nhập.</summary>
[ApiController]
[Route("api/v1/properties")]
[Authorize(Roles = "Owner")]
public class PropertiesController(IPropertyService properties) : ControllerBase
{
    /// <summary>Danh sách nhà trọ.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PropertyDto>>> List(CancellationToken ct) =>
        Ok(await properties.ListAsync(ct));

    /// <summary>Chi tiết một nhà trọ.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PropertyDto>> Get(Guid id, CancellationToken ct) =>
        await properties.GetAsync(id, ct);

    /// <summary>Tạo nhà trọ.</summary>
    [HttpPost]
    public async Task<ActionResult<PropertyDto>> Create(PropertyRequest request, CancellationToken ct)
    {
        var created = await properties.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    /// <summary>Sửa nhà trọ.</summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<PropertyDto>> Update(Guid id, PropertyRequest request, CancellationToken ct) =>
        await properties.UpdateAsync(id, request, ct);
}
