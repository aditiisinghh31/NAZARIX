using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nazarix.Application.DTOs;
using Nazarix.Application.Services;

namespace Nazarix.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin")]
[Route("api/admin")]
public sealed class AdminController(IAdminService adminService) : ControllerBase
{
    [HttpGet("overview")]
    [Authorize(Policy = Policies.ReviewerOrAdmin)]
    [ProducesResponseType<AdminOverviewResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AdminOverviewResponse>> GetOverview(CancellationToken cancellationToken)
        => Ok(await adminService.GetOverviewAsync(cancellationToken));

    [HttpGet("users")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType<IReadOnlyList<AdminUserSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AdminUserSummaryDto>>> GetUsers(CancellationToken cancellationToken)
        => Ok(await adminService.GetUsersAsync(cancellationToken));

    [HttpPut("users/{id:guid}/roles")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType<AdminUserSummaryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AdminUserSummaryDto>> UpdateUserRoles(
        Guid id,
        [FromBody] UpdateUserRolesRequest request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetOwnerId(out var actorId))
            return Unauthorized();

        var actorEmail = User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue(JwtRegisteredClaimNames.Email);
        var result = await adminService.UpdateUserRolesAsync(actorId, actorEmail, id, request, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPatch("users/{id:guid}/lockout")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType<AdminUserSummaryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AdminUserSummaryDto>> SetUserLockout(
        Guid id,
        [FromBody] UpdateUserLockoutRequest request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetOwnerId(out var actorId))
            return Unauthorized();

        var actorEmail = User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue(JwtRegisteredClaimNames.Email);
        var result = await adminService.SetUserLockoutAsync(actorId, actorEmail, id, request, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPatch("evidence/{id:guid}/moderate")]
    [Authorize(Policy = Policies.ReviewerOrAdmin)]
    [ProducesResponseType<SavedEvidenceDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SavedEvidenceDto>> ModerateEvidence(
        Guid id,
        [FromBody] AdminModerateEvidenceRequest request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetOwnerId(out var actorId))
            return Unauthorized();

        var actorEmail = User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue(JwtRegisteredClaimNames.Email);
        var result = await adminService.ModerateEvidenceAsync(actorId, actorEmail, id, request, cancellationToken);
        return ToActionResult(result);
    }

    [HttpGet("audit-logs")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType<IReadOnlyList<AuditLogDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AuditLogDto>>> GetAuditLogs(
        [FromQuery, Range(1, 500)] int limit = 100,
        CancellationToken cancellationToken = default)
        => Ok(await adminService.GetAuditLogsAsync(limit, cancellationToken));

    [HttpGet("legacy-evidence")]
    [Authorize(Policy = Policies.ReviewerOrAdmin)]
    [ProducesResponseType<LegacyEvidenceOverviewResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LegacyEvidenceOverviewResponse>> GetLegacyEvidence(
        [FromQuery, Range(1, 500)] int limit = 100,
        CancellationToken cancellationToken = default)
        => Ok(await adminService.GetLegacyEvidenceAsync(limit, cancellationToken));

    private ActionResult<T> ToActionResult<T>(AdminActionResult<T> result)
    {
        if (result.Succeeded)
            return Ok(result.Value);

        if (result.ErrorCode == "not_found")
        {
            return Problem(
                title: "Resource not found",
                detail: result.ErrorMessage,
                statusCode: StatusCodes.Status404NotFound);
        }

        return Problem(
            title: "Administrative operation rejected",
            detail: result.ErrorMessage,
            statusCode: StatusCodes.Status400BadRequest);
    }
}
