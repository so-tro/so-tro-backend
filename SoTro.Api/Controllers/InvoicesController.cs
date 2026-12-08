using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SoTro.Application.DTOs.Invoices;
using SoTro.Application.Interfaces.Services;

namespace SoTro.Api.Controllers;

/// <summary>Hóa đơn của chủ trọ. Có vòng đời riêng nên không dùng base CRUD.</summary>
[ApiController]
[Route("api/v1/invoices")]
[Authorize(Roles = "Owner")]
public class InvoicesController(IInvoiceService invoices) : ControllerBase
{
    // ---- Theo nhà và kỳ ----

    /// <summary>Hóa đơn của một kỳ.</summary>
    [HttpGet("~/api/v1/properties/{propertyId:guid}/invoices")]
    public async Task<ActionResult<InvoiceListDto>> List(Guid propertyId, DateOnly period, CancellationToken ct) =>
        await invoices.ListAsync(propertyId, period, ct);

    /// <summary>Tạo hoặc cập nhật nháp.</summary>
    [HttpPost("~/api/v1/properties/{propertyId:guid}/invoices/generate")]
    public async Task<ActionResult<InvoiceListDto>> Generate(
        Guid propertyId, PeriodRequest request, CancellationToken ct) =>
        await invoices.GenerateAsync(propertyId, request.Period!.Value, ct);

    /// <summary>Phát hành mọi nháp của kỳ.</summary>
    [HttpPost("~/api/v1/properties/{propertyId:guid}/invoices/issue")]
    public async Task<ActionResult<InvoiceListDto>> IssueAll(
        Guid propertyId, PeriodRequest request, CancellationToken ct) =>
        await invoices.IssueAllAsync(propertyId, request.Period!.Value, ct);

    // ---- Một hóa đơn ----

    /// <summary>Chi tiết.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<InvoiceDto>> Get(Guid id, CancellationToken ct) =>
        await invoices.GetAsync(id, ct);

    /// <summary>Phát hành.</summary>
    [HttpPost("{id:guid}/issue")]
    public async Task<ActionResult<InvoiceDto>> Issue(Guid id, CancellationToken ct) =>
        await invoices.IssueAsync(id, ct);

    /// <summary>Hủy hóa đơn đã phát hành.</summary>
    [HttpPost("{id:guid}/void")]
    public async Task<ActionResult<InvoiceDto>> Void(Guid id, VoidRequest request, CancellationToken ct) =>
        await invoices.VoidAsync(id, request, ct);

    /// <summary>Thêm khoản tay.</summary>
    [HttpPost("{id:guid}/adjustments")]
    public async Task<ActionResult<InvoiceDto>> AddAdjustment(
        Guid id, AdjustmentRequest request, CancellationToken ct) =>
        await invoices.AddAdjustmentAsync(id, request, ct);

    /// <summary>Bỏ khoản tay.</summary>
    [HttpDelete("{id:guid}/adjustments/{lineId:guid}")]
    public async Task<ActionResult<InvoiceDto>> RemoveAdjustment(Guid id, Guid lineId, CancellationToken ct) =>
        await invoices.RemoveAdjustmentAsync(id, lineId, ct);

    /// <summary>Xóa nháp.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await invoices.DeleteDraftAsync(id, ct);
        return NoContent();
    }
}

/// <summary>Người thuê xem hóa đơn qua link, không cần đăng nhập.</summary>
[ApiController]
[Route("api/v1/public/invoices")]
[AllowAnonymous]
public class PublicInvoicesController(IInvoiceService invoices) : ControllerBase
{
    /// <summary>Hóa đơn theo mã trong link.</summary>
    [HttpGet("{token}")]
    public async Task<ActionResult<PublicInvoiceDto>> Get(string token, CancellationToken ct) =>
        await invoices.GetPublicAsync(token, ct);
}
