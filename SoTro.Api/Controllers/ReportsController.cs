using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SoTro.Application.DTOs.Reports;
using SoTro.Application.Interfaces.Services;

namespace SoTro.Api.Controllers;

/// <summary>Báo cáo, chỉ đọc.</summary>
[ApiController]
[Route("api/v1/properties/{propertyId:guid}/reports")]
[Authorize(Roles = "Owner")]
public class ReportsController(IReportService reports) : ControllerBase
{
    /// <summary>Số liệu tính đến một kỳ.</summary>
    [HttpGet]
    public async Task<ActionResult<ReportDto>> Get(Guid propertyId, DateOnly period, CancellationToken ct) =>
        await reports.GetAsync(propertyId, period, ct);
}
