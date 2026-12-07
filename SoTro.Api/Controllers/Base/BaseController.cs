using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SoTro.Application.Interfaces.Services;

namespace SoTro.Api.Controllers.Base;

/// <summary>
/// Có sẵn sửa và xóa theo id, chỉ cho chủ trọ. Lớp con ghi đè khi cần làm khác,
/// hoặc ghi đè kèm [NonAction] để không mở API đó.
/// </summary>
[ApiController]
[Authorize(Roles = "Owner")]
public abstract class BaseController<TService, TRequest, TDto>(TService service) : ControllerBase
    where TService : IBaseService<TRequest, TDto>
{
    /// <summary>Service của lớp con, dùng cho các API riêng.</summary>
    protected TService Service { get; } = service;

    /// <summary>Sửa bản ghi.</summary>
    [HttpPut("{id:guid}")]
    public virtual async Task<ActionResult<TDto>> Update(Guid id, TRequest request, CancellationToken ct) =>
        Ok(await Service.UpdateAsync(id, request, ct));

    /// <summary>Xóa bản ghi.</summary>
    [HttpDelete("{id:guid}")]
    public virtual async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await Service.DeleteAsync(id, ct);
        return NoContent();
    }
}
