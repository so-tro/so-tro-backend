using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SoTro.Application.DTOs.Invoices;
using SoTro.Application.Interfaces.Services;

namespace SoTro.Api.Controllers;

/// <summary>Thu tiền và công nợ. Lần thu chỉ thêm và hủy nên không dùng base CRUD.</summary>
[ApiController]
[Route("api/v1/invoices/{id:guid}/payments")]
[Authorize(Roles = "Owner")]
public class PaymentsController(IPaymentService payments) : ControllerBase
{
    /// <summary>Ghi một lần thu.</summary>
    [HttpPost]
    public async Task<ActionResult<InvoiceDto>> Add(Guid id, PaymentRequest request, CancellationToken ct) =>
        await payments.AddAsync(id, request, ct);

    /// <summary>Hủy một lần thu.</summary>
    [HttpPost("{paymentId:guid}/void")]
    public async Task<ActionResult<InvoiceDto>> Void(
        Guid id, Guid paymentId, VoidRequest request, CancellationToken ct) =>
        await payments.VoidAsync(id, paymentId, request, ct);

    /// <summary>Công nợ của một nhà.</summary>
    [HttpGet("~/api/v1/properties/{propertyId:guid}/debts")]
    public async Task<ActionResult<DebtListDto>> Debts(Guid propertyId, CancellationToken ct) =>
        await payments.ListDebtsAsync(propertyId, ct);
}
