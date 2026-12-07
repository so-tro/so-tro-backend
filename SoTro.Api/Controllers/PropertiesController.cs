using Microsoft.AspNetCore.Mvc;
using SoTro.Api.Controllers.Base;
using SoTro.Application.DTOs.Properties;
using SoTro.Application.Interfaces.Services;

namespace SoTro.Api.Controllers;

/// <summary>Nhà trọ của chủ trọ đang đăng nhập.</summary>
[Route("api/v1/properties")]
public class PropertiesController(IPropertyService properties)
    : CrudController<IPropertyService, PropertyRequest, PropertyDto>(properties)
{
    // Trả 201 kèm địa chỉ của nhà vừa tạo.
    public override async Task<ActionResult<PropertyDto>> Create(PropertyRequest request, CancellationToken ct)
    {
        var created = await Service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    // Chưa cho xóa nhà trọ.
    [NonAction]
    public override Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        Task.FromResult<IActionResult>(NotFound());
}
