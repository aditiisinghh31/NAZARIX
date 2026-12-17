using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nazarix.Application.DTOs;
using Nazarix.Application.Exceptions;
using Nazarix.Application.Services;

namespace Nazarix.Api.Controllers;

[ApiController]
[AllowAnonymous]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/ethical-mirror")]
[Route("api/ethical-mirror")]
public sealed class EthicalMirrorController(
    IEthicalMirrorService ethicalMirrorService,
    ILogger<EthicalMirrorController> logger) : ControllerBase
{
    [HttpGet("criteria")]
    [ProducesResponseType<IReadOnlyList<EthicalCriterionDefinitionDto>>(StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<EthicalCriterionDefinitionDto>> GetCriteria()
        => Ok(ethicalMirrorService.GetCriteriaDefinitions());

    [HttpPost("assess")]
    [ProducesResponseType<EthicalMirrorAssessmentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<EthicalMirrorAssessmentResponse>> Assess(
        [FromBody] AssessMerchantRequest request,
        CancellationToken cancellationToken)
    {
        Guid? ownerId = User.TryGetOwnerId(out var parsedOwnerId) ? parsedOwnerId : null;

        try
        {
            var result = await ethicalMirrorService.AssessAsync(request, ownerId, cancellationToken);
            logger.LogInformation(
                "Ethical Mirror assessment completed (ClarityScore: {Score}, Band: {Band}, Coverage: {Coverage}%, LinkedEvidence: {LinkedCount})",
                result.DecisionClarityScore,
                result.ClarityBand,
                result.VerifiedCoveragePercent,
                result.LinkedEvidenceCount);

            return Ok(result);
        }
        catch (DomainValidationException ex)
        {
            logger.LogWarning("Ethical Mirror request validation failed: {Reason}", ex.Message);
            return Problem(
                title: "Invalid Ethical Mirror request",
                detail: ex.Message,
                statusCode: StatusCodes.Status400BadRequest);
        }
    }
}
