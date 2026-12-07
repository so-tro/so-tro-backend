using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SoTro.Application.DTOs.Pricing;
using SoTro.Application.Interfaces.Services;

namespace SoTro.Api.Controllers;

/// <summary>Tài khoản nhận tiền.</summary>
[ApiController]
[Route("api/v1/bank-accounts")]
[Authorize(Roles = "Owner")]
public class BankAccountsController(IBankAccountService accounts) : ControllerBase
{
    /// <summary>Danh sách tài khoản.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BankAccountDto>>> List(CancellationToken ct) =>
        Ok(await accounts.ListAsync(ct));

    /// <summary>Thêm tài khoản.</summary>
    [HttpPost]
    public async Task<ActionResult<BankAccountDto>> Create(BankAccountRequest request, CancellationToken ct) =>
        await accounts.CreateAsync(request, ct);

    /// <summary>Sửa tài khoản.</summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<BankAccountDto>> Update(Guid id, BankAccountRequest request, CancellationToken ct) =>
        await accounts.UpdateAsync(id, request, ct);

    /// <summary>Xóa tài khoản.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await accounts.DeleteAsync(id, ct);
        return NoContent();
    }
}

/// <summary>Giá điện nước và phí dịch vụ của từng nhà.</summary>
[ApiController]
[Route("api/v1")]
[Authorize(Roles = "Owner")]
public class PricingController(IPricingService pricing, IServiceFeeService fees) : ControllerBase
{
    // ---- Giá điện nước ----

    /// <summary>Cấu hình giá của nhà.</summary>
    [HttpGet("properties/{propertyId:guid}/tariffs")]
    public async Task<ActionResult<PricingDto>> Get(Guid propertyId, CancellationToken ct) =>
        await pricing.GetAsync(propertyId, ct);

    /// <summary>Lưu cấu hình giá.</summary>
    [HttpPut("properties/{propertyId:guid}/tariffs")]
    public async Task<ActionResult<PricingDto>> Save(Guid propertyId, PricingRequest request, CancellationToken ct) =>
        await pricing.SaveAsync(propertyId, request, ct);

    // ---- Phí dịch vụ ----

    /// <summary>Phí dịch vụ của nhà.</summary>
    [HttpGet("properties/{propertyId:guid}/service-fees")]
    public async Task<ActionResult<IReadOnlyList<ServiceFeeDto>>> ListFees(Guid propertyId, CancellationToken ct) =>
        Ok(await fees.ListAsync(propertyId, ct));

    /// <summary>Thêm phí dịch vụ.</summary>
    [HttpPost("properties/{propertyId:guid}/service-fees")]
    public async Task<ActionResult<ServiceFeeDto>> CreateFee(
        Guid propertyId, ServiceFeeRequest request, CancellationToken ct) =>
        await fees.CreateAsync(propertyId, request, ct);

    /// <summary>Sửa phí dịch vụ.</summary>
    [HttpPut("service-fees/{id:guid}")]
    public async Task<ActionResult<ServiceFeeDto>> UpdateFee(Guid id, ServiceFeeRequest request, CancellationToken ct) =>
        await fees.UpdateAsync(id, request, ct);

    /// <summary>Xóa phí dịch vụ.</summary>
    [HttpDelete("service-fees/{id:guid}")]
    public async Task<IActionResult> DeleteFee(Guid id, CancellationToken ct)
    {
        await fees.DeleteAsync(id, ct);
        return NoContent();
    }
}
