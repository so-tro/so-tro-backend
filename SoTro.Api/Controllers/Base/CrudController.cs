using Microsoft.AspNetCore.Mvc;
using SoTro.Application.Interfaces.Services;

namespace SoTro.Api.Controllers.Base;

/// <summary>
/// Thêm danh sách, chi tiết, tạo mới vào BaseController. Dùng cho bản ghi có đường dẫn riêng,
/// không nằm dưới bản ghi cha.
/// </summary>
public abstract class CrudController<TService, TRequest, TDto>(TService service)
    : BaseController<TService, TRequest, TDto>(service)
    where TService : ICrudService<TRequest, TDto>
{
    /// <summary>Danh sách.</summary>
    [HttpGet]
    public virtual async Task<ActionResult<IReadOnlyList<TDto>>> List(CancellationToken ct) =>
        Ok(await Service.ListAsync(ct));

    /// <summary>Chi tiết.</summary>
    [HttpGet("{id:guid}")]
    public virtual async Task<ActionResult<TDto>> Get(Guid id, CancellationToken ct) =>
        Ok(await Service.GetAsync(id, ct));

    /// <summary>Tạo mới.</summary>
    [HttpPost]
    public virtual async Task<ActionResult<TDto>> Create(TRequest request, CancellationToken ct) =>
        Ok(await Service.CreateAsync(request, ct));
}
