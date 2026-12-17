using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nazarix.Application.DTOs;
using Nazarix.Application.Exceptions;
using Nazarix.Application.Services;

namespace Nazarix.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/evidence")]
[Route("api/evidence")]
[Authorize(Policy = Policies.EvidenceOwner)]
public sealed class EvidenceController(
    IEvidenceService evidenceService,
    ILogger<EvidenceController> logger)
    : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<EvidenceListResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<EvidenceListResponse>> GetAll(
        [FromQuery, Range(1, 500)] int? limit,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetOwnerId(out var ownerId))
            return Unauthorized();

        var response = await evidenceService.GetAllForOwnerAsync(ownerId, cancellationToken);
        if (limit.HasValue && response.Records.Count > limit.Value)
        {
            var bounded = response.Records.Take(limit.Value).ToList();
            return Ok(new EvidenceListResponse(response.TotalRecords, bounded));
        }

        return Ok(response);
    }

    [HttpGet("audit")]
    [Authorize(Policy = Policies.ReviewerOrAdmin)]
    [ProducesResponseType<EvidenceListResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<EvidenceListResponse>> GetAllForAudit(
        [FromQuery, Range(1, 500)] int? limit,
        CancellationToken cancellationToken)
    {
        var response = await evidenceService.GetAllForAuditAsync(cancellationToken);
        if (limit.HasValue && response.Records.Count > limit.Value)
        {
            var bounded = response.Records.Take(limit.Value).ToList();
            return Ok(new EvidenceListResponse(response.TotalRecords, bounded));
        }

        return Ok(response);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<SavedEvidenceDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SavedEvidenceDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetOwnerId(out var ownerId))
            return Unauthorized();

        var result = await evidenceService.GetByIdForOwnerAsync(id, ownerId, cancellationToken);
        if (result.Status == EvidenceAccessStatus.Forbidden)
        {
            logger.LogWarning("Cross-owner read blocked for record {RecordId} by user {UserId}", id, ownerId);
        }

        return result.Status switch
        {
            EvidenceAccessStatus.Success => Ok(result.Value),
            EvidenceAccessStatus.Forbidden => Forbid(),
            _ => NotFound()
        };
    }

    [HttpPost]
    [ProducesResponseType<SavedEvidenceDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<SavedEvidenceDto>> Create(
        [FromBody] CreateSavedEvidenceRequest request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetOwnerId(out var ownerId))
            return Unauthorized();

        var created = await evidenceService.CreateAsync(ownerId, request, cancellationToken);
        logger.LogInformation(
            "Saved evidence {RecordId} created by owner {OwnerId} for rule {RuleId} ({Severity})",
            created.Id,
            ownerId,
            created.RuleId,
            created.Severity);

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPatch("{id:guid}/review")]
    [ProducesResponseType<SavedEvidenceDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SavedEvidenceDto>> UpdateReviewStatus(
        Guid id,
        [FromBody] UpdateEvidenceReviewRequest request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetOwnerId(out var ownerId))
            return Unauthorized();

        var result = await evidenceService.UpdateReviewStatusForOwnerAsync(
            id,
            ownerId,
            request,
            cancellationToken);

        switch (result.Status)
        {
            case EvidenceAccessStatus.Success:
                logger.LogInformation(
                    "Evidence {RecordId} review status updated to {ReviewStatus} by owner {OwnerId}",
                    id,
                    result.Value!.ReviewStatus,
                    ownerId);
                return Ok(result.Value);
            case EvidenceAccessStatus.Forbidden:
                logger.LogWarning("Cross-owner review update blocked for record {RecordId} by user {UserId}", id, ownerId);
                return Forbid();
            case EvidenceAccessStatus.Conflict:
                logger.LogWarning("Optimistic concurrency conflict updating evidence {RecordId} for owner {OwnerId}", id, ownerId);
                return Problem(
                    title: "Concurrency conflict",
                    detail: "The evidence record was modified by another request. Reload the latest version and retry.",
                    statusCode: StatusCodes.Status409Conflict,
                    type: "https://tools.ietf.org/html/rfc9110#section-15.5.10");
            default:
                return NotFound();
        }
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetOwnerId(out var ownerId))
            return Unauthorized();

        var status = await evidenceService.DeleteForOwnerAsync(id, ownerId, cancellationToken);
        if (status == EvidenceAccessStatus.Success)
        {
            logger.LogInformation("Evidence {RecordId} deleted by owner {OwnerId}", id, ownerId);
            return NoContent();
        }

        if (status == EvidenceAccessStatus.Forbidden)
        {
            logger.LogWarning("Cross-owner delete blocked for record {RecordId} by user {UserId}", id, ownerId);
            return Forbid();
        }

        return NotFound();
    }

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> DeleteAll(
        [FromQuery] bool confirm = false,
        CancellationToken cancellationToken = default)
    {
        if (!User.TryGetOwnerId(out var ownerId))
            return Unauthorized();

        if (!confirm)
        {
            return Problem(
                title: "Confirmation required",
                detail: "Pass '?confirm=true' to clear all your saved evidence records.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var deletedCount = await evidenceService.DeleteAllForOwnerAsync(ownerId, cancellationToken);
        logger.LogInformation("Cleared {DeletedCount} evidence record(s) for owner {OwnerId}", deletedCount, ownerId);
        return Ok(new { deletedCount });
    }

    [HttpPost("report/pdf")]
    [Produces("application/pdf")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GeneratePdfReport(
        [FromBody] GenerateEvidenceReportRequest request,
        [FromServices] IEvidenceReportService reportService,
        CancellationToken cancellationToken = default)
    {
        if (!User.TryGetOwnerId(out var ownerId))
            return Unauthorized();

        var ownerLabel = User.FindFirstValue(ClaimTypes.Email)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Email);

        try
        {
            var report = await reportService.GeneratePdfAsync(
                ownerId,
                ownerLabel,
                request ?? new GenerateEvidenceReportRequest(),
                cancellationToken);

            logger.LogInformation(
                "Generated PDF evidence report for owner {OwnerId} (Language: {Language}, SizeBytes: {SizeBytes})",
                ownerId,
                request?.Language ?? "en",
                report.Content.Length);

            return File(report.Content, report.ContentType, report.FileName);
        }
        catch (DomainValidationException ex)
        {
            logger.LogWarning("Evidence PDF report rejected for owner {OwnerId}: {Reason}", ownerId, ex.Message);
            return Problem(
                title: "Cannot generate evidence PDF report",
                detail: ex.Message,
                statusCode: StatusCodes.Status400BadRequest);
        }
    }
}
