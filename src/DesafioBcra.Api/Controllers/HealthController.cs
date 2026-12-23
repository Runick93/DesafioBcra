using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace DesafioBcra.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public sealed class HealthController(
    ILogger<HealthController> logger,
    HealthCheckService healthCheckService) : ControllerBase
{
    /// <summary>
    /// Retorna el estado de salud de la aplicacion.
    /// </summary>
    /// <returns>JSON con el status de la aplicacion.</returns>
    [HttpGet("status")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> StatusAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation(">> Nueva solicitud para '{Path}'.", Request.Path);

        var report = await healthCheckService.CheckHealthAsync(cancellationToken);

        var payload = new
        {
            status = report.Status.ToString(),
            totalDurationMs = Math.Round(report.TotalDuration.TotalMilliseconds, 2),
            services = report.Entries.ToDictionary(
                entry => entry.Key,
                entry => new
                {
                    status = entry.Value.Status.ToString(),
                    description = entry.Value.Description,
                    durationMs = Math.Round(entry.Value.Duration.TotalMilliseconds, 2),
                    error = entry.Value.Exception?.Message
                })
        };

        return Ok(payload);
    }

    [HttpGet("ping")]
    [ProducesResponseType<string>(StatusCodes.Status200OK)]
    public ActionResult<string> Ping()
    {
        return Ok("OK");
    }
}
