using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SoTro.Application.Interfaces.Services;

namespace SoTro.Api.Controllers;

/// <summary>Nơi ngân hàng hoặc nhà cung cấp gửi biến động số dư. Không đăng nhập, xác thực bằng khóa trong header.</summary>
[ApiController]
[AllowAnonymous]
[Route("api/v1/webhooks/bank")]
public class BankWebhookController(IBankWebhookService webhooks) : ControllerBase
{
    // Webhook thật chỉ vài trăm byte; chặn sớm để không ai nhồi dữ liệu lớn vào.
    private const int MaxBodyBytes = 16 * 1024;

    /// <summary>Nhận một giao dịch. Trả {"success": true} khi đã ghi (hoặc đã có sẵn) để nhà cung cấp không gửi lại.</summary>
    [HttpPost("{provider}/{integrationId:guid}")]
    [RequestSizeLimit(MaxBodyBytes)]
    public async Task<IActionResult> Receive(string provider, Guid integrationId, CancellationToken ct)
    {
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync(ct);
        await webhooks.ReceiveAsync(provider, integrationId, Request.Headers.Authorization.ToString(), body, ct);
        return Ok(new { success = true });
    }
}
