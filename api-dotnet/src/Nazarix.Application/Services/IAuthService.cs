using Nazarix.Application.DTOs;

namespace Nazarix.Application.Services;

public interface IAuthService
{
    Task<AuthResult> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default);

    Task<AuthResult> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default);

    Task<AuthResult> RefreshAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default);

    Task<bool> LogoutAsync(
        Guid userId,
        LogoutRequest request,
        CancellationToken cancellationToken = default);

    Task<UserProfileDto?> GetProfileAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
