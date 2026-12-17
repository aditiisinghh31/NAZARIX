using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nazarix.Application.DTOs;
using Nazarix.Application.Services;

namespace Nazarix.Api.Controllers;

[ApiController]
[Authorize(Policy = Policies.EvidenceOwner)]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/guardian")]
[Route("api/guardian")]
public sealed class GuardianController(
    IConsumerGuardianService guardianService,
    ILogger<GuardianController> logger) : ControllerBase
{
    [HttpGet("summary")]
    [ProducesResponseType<ConsumerGuardianSummaryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ConsumerGuardianSummaryResponse>> GetSummary(
        CancellationToken cancellationToken)
    {
        if (!User.TryGetOwnerId(out var ownerId))
        {
            return Unauthorized();
        }

        var summary = await guardianService.GetSummaryForOwnerAsync(ownerId, cancellationToken);
        logger.LogInformation(
            "Consumer Guardian summary generated for owner {OwnerId} (Posture: {Posture}, Total: {Total}, Alerts: {AlertCount})",
            ownerId,
            summary.RiskPosture,
            summary.TotalSavedFindings,
            summary.Alerts.Count);

        return Ok(summary);
    }
}
