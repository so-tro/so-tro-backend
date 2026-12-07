using Microsoft.AspNetCore.Mvc;
using SoTro.Api.Controllers.Base;
using SoTro.Application.DTOs.Pricing;
using SoTro.Application.Interfaces.Services;

namespace SoTro.Api.Controllers;

/// <summary>Phí dịch vụ của từng nhà. Danh sách, sửa, xóa lấy từ base.</summary>
[ResourceName("service-fees")]
[Route("api/v1/[controller]")]
public class ServiceFeesController(IServiceFeeService fees)
    : PropertyChildController<IServiceFeeService, ServiceFeeRequest, ServiceFeeDto>(fees)
{
    // ---- Theo nhà ----

    /// <summary>Thêm phí dịch vụ.</summary>
    [HttpPost("~/api/v1/properties/{propertyId:guid}/service-fees")]
    public async Task<ActionResult<ServiceFeeDto>> Create(
        Guid propertyId, ServiceFeeRequest request, CancellationToken ct) =>
        await Service.CreateAsync(propertyId, request, ct);
}
