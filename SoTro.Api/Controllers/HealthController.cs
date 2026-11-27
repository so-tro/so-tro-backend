using Microsoft.AspNetCore.Mvc;
using SoTro.Api.Data;

namespace SoTro.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var databaseConnected = await db.Database.CanConnectAsync(cancellationToken);
        return Ok(new { status = "ok", database = databaseConnected });
    }
}