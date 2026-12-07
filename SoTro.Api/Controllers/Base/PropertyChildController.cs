using Microsoft.AspNetCore.Mvc;
using SoTro.Application.Interfaces.Services;

namespace SoTro.Api.Controllers.Base;

/// <summary>
/// Thêm danh sách theo nhà trọ vào BaseController. Lớp con gắn [ResourceName] để đặt tên đường dẫn,
/// ví dụ "rooms" cho ra properties/{propertyId}/rooms.
/// </summary>
public abstract class PropertyChildController<TService, TRequest, TDto>(TService service)
    : BaseController<TService, TRequest, TDto>(service)
    where TService : IPropertyChildService<TRequest, TDto>
{
    /// <summary>Danh sách của một nhà.</summary>
    [HttpGet("~/api/v1/properties/{propertyId:guid}/[controller]")]
    public virtual async Task<ActionResult<IReadOnlyList<TDto>>> List(Guid propertyId, CancellationToken ct) =>
        Ok(await Service.ListAsync(propertyId, ct));
}
