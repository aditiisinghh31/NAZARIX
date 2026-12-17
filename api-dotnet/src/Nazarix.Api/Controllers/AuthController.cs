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
[Route("api/v{version:apiVersion}/auth")]
[Route("api/auth")]
public sealed class AuthController(
    IAuthService authService,
    ILogger<AuthController> logger) : ControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthResponse>> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authService.RegisterAsync(request, cancellationToken);
        if (!result.Succeeded)
        {
            logger.LogWarning("User registration failed with code {ErrorCode}", result.ErrorCode);

            var status = result.ErrorCode == "duplicate_email"
                ? StatusCodes.Status409Conflict
                : StatusCodes.Status400BadRequest;

            return Problem(
                title: "Registration failed",
                detail: string.Join(" ", result.Errors ?? []),
                statusCode: status);
        }

        logger.LogInformation("User {UserId} registered", result.Response!.User.Id);
        return CreatedAtAction(nameof(Me), result.Response);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<AuthResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authService.LoginAsync(request, cancellationToken);
        if (!result.Succeeded)
        {
            logger.LogWarning("Authentication attempt failed with code {ErrorCode}", result.ErrorCode);

            var status = result.ErrorCode == "account_locked"
                ? StatusCodes.Status423Locked
                : StatusCodes.Status401Unauthorized;

            return Problem(
                title: "Authentication failed",
                detail: string.Join(" ", result.Errors ?? []),
                statusCode: status);
        }

        logger.LogInformation("User {UserId} signed in", result.Response!.User.Id);
        return Ok(result.Response);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Refresh(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authService.RefreshAsync(request, cancellationToken);
        if (!result.Succeeded)
        {
            logger.LogWarning("Refresh token exchange rejected with code {ErrorCode}", result.ErrorCode);

            return Problem(
                title: "Token refresh failed",
                detail: string.Join(" ", result.Errors ?? []),
                statusCode: StatusCodes.Status401Unauthorized);
        }

        logger.LogInformation("Refresh token rotated for user {UserId}", result.Response!.User.Id);
        return Ok(result.Response);
    }

    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout(
        [FromBody] LogoutRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        await authService.LogoutAsync(userId, request, cancellationToken);
        logger.LogInformation("User {UserId} signed out", userId);
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<UserProfileDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserProfileDto>> Me(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var profile = await authService.GetProfileAsync(userId, cancellationToken);
        return profile is null ? Unauthorized() : Ok(profile);
    }

    private bool TryGetUserId(out Guid userId)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return Guid.TryParse(raw, out userId);
    }
}
