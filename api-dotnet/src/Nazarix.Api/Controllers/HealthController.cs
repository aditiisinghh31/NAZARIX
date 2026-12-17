using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nazarix.Application.Abstractions;

namespace Nazarix.Api.Controllers;

[ApiController]
[AllowAnonymous]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/health")]
[Route("api/health")]
public sealed class HealthController(
    IDatabaseHealthChecker healthChecker,
    ILogger<HealthController> logger)
    : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var canConnect = await healthChecker.CanConnectAsync(cancellationToken);

        if (!canConnect)
        {
            logger.LogWarning("Health check degraded: database connectivity check failed");
        }

        var payload = new
        {
            status = canConnect ? "online" : "degraded",
            database = canConnect ? "connected" : "disconnected",
            service = "Nazarix.Api"
        };

        return canConnect
            ? Ok(payload)
            : StatusCode(StatusCodes.Status503ServiceUnavailable, payload);
    }
}
