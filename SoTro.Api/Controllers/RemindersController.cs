using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SoTro.Application.DTOs.Reminders;
using SoTro.Application.Interfaces.Services;

namespace SoTro.Api.Controllers;

/// <summary>Nhắc nợ: danh sách phòng cần nhắc và ghi lại các lần đã nhắc.</summary>
[ApiController]
[Authorize(Roles = "Owner")]
public class RemindersController(IReminderService reminders) : ControllerBase
{
    /// <summary>Các phòng còn nợ của một nhà.</summary>
    [HttpGet("api/v1/properties/{propertyId:guid}/reminders")]
    public async Task<ActionResult<ReminderListDto>> List(Guid propertyId, CancellationToken ct) =>
        await reminders.ListAsync(propertyId, ct);

    /// <summary>Ghi nhận đã nhắc một hóa đơn.</summary>
    [HttpPost("api/v1/invoices/{id:guid}/reminders")]
    public async Task<ActionResult<ReminderLogDto>> Log(Guid id, ReminderRequest request, CancellationToken ct) =>
        await reminders.LogAsync(id, request, ct);
}
