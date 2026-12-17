using System.ComponentModel.DataAnnotations;

namespace Nazarix.Application.DTOs;

public sealed class RegisterRequest
{
    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string DisplayName { get; set; } = string.Empty;
}

public sealed class LoginRequest
{
    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string Password { get; set; } = string.Empty;
}

public sealed class RefreshTokenRequest
{
    [Required]
    [StringLength(512, MinimumLength = 16)]
    public string RefreshToken { get; set; } = string.Empty;
}

public sealed class LogoutRequest
{
    [Required]
    [StringLength(512, MinimumLength = 16)]
    public string RefreshToken { get; set; } = string.Empty;
}

public sealed record UserProfileDto(
    Guid Id,
    string Email,
    string DisplayName,
    IReadOnlyList<string> Roles);

public sealed record AuthResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc,
    UserProfileDto User);

public sealed record AuthResult(
    bool Succeeded,
    AuthResponse? Response = null,
    string? ErrorCode = null,
    IReadOnlyList<string>? Errors = null)
{
    public static AuthResult Success(AuthResponse response) =>
        new(true, response);

    public static AuthResult Failure(string errorCode, params string[] errors) =>
        new(false, null, errorCode, errors);
}
