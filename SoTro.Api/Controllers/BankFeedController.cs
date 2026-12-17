using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SoTro.Application.DTOs.Admin;
using SoTro.Application.DTOs.BankFeed;
using SoTro.Application.Interfaces.Services;
using SoTro.Domain.Enums;

namespace SoTro.Api.Controllers;

/// <summary>Chủ trọ quản lý kết nối ngân hàng và đối soát giao dịch.</summary>
[ApiController]
[Route("api/v1")]
[Authorize(Roles = "Owner")]
public class BankFeedController(IBankFeedService feed) : ControllerBase
{
    // ---- Kết nối ----

    /// <summary>Đã kết nối chưa và còn bao nhiêu giao dịch chờ.</summary>
    [HttpGet("bank-feed")]
    public async Task<ActionResult<BankFeedStatusDto>> Status(CancellationToken ct) =>
        await feed.GetStatusAsync(ct);

    /// <summary>Tạo kết nối hoặc tạo lại khóa. Khóa chỉ hiện ở lần này.</summary>
    [HttpPost("bank-feed")]
    public async Task<ActionResult<BankFeedConnectionDto>> Connect(CancellationToken ct) =>
        await feed.ConnectAsync(BankFeedProvider.SePay, ct);

    /// <summary>Ngắt kết nối.</summary>
    [HttpDelete("bank-feed")]
    public async Task<IActionResult> Disconnect(CancellationToken ct)
    {
        await feed.DisconnectAsync(ct);
        return NoContent();
    }

    // ---- Giao dịch ----

    /// <summary>Danh sách giao dịch, lọc theo trạng thái.</summary>
    [HttpGet("bank-transactions")]
    public async Task<ActionResult<PageDto<BankTransactionDto>>> List(
        [FromQuery] BankTransactionStatus? status, [FromQuery] int page, CancellationToken ct) =>
        await feed.ListAsync(status, page, ct);

    /// <summary>Gán giao dịch cho một hóa đơn.</summary>
    [HttpPost("bank-transactions/{id:guid}/assign")]
    public async Task<ActionResult<BankTransactionDto>> Assign(
        Guid id, AssignTransactionRequest request, CancellationToken ct) =>
        await feed.AssignAsync(id, request, ct);

    /// <summary>Bỏ qua giao dịch.</summary>
    [HttpPost("bank-transactions/{id:guid}/ignore")]
    public async Task<ActionResult<BankTransactionDto>> Ignore(Guid id, CancellationToken ct) =>
        await feed.IgnoreAsync(id, ct);

    /// <summary>Đối soát lại giao dịch chưa khớp.</summary>
    [HttpPost("bank-transactions/{id:guid}/rematch")]
    public async Task<ActionResult<BankTransactionDto>> Rematch(Guid id, CancellationToken ct) =>
        await feed.RematchAsync(id, ct);
}
