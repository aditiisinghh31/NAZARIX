using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Nazarix.Application.DTOs;
using Nazarix.Application.Services;
using Nazarix.Domain;
using Nazarix.Infrastructure.Persistence;

namespace Nazarix.Infrastructure.Identity;

public sealed class AuthService(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole<Guid>> roleManager,
    NazarixDbContext dbContext,
    IJwtTokenService jwtTokenService) : IAuthService
{
    public async Task<AuthResult> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedEmail = request.Email.Trim();
        var existingUser = await userManager.FindByEmailAsync(normalizedEmail);
        if (existingUser is not null)
        {
            return AuthResult.Failure("duplicate_email", "An account with this email already exists.");
        }

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = normalizedEmail,
            Email = normalizedEmail,
            DisplayName = request.DisplayName.Trim(),
            EmailConfirmed = true
        };

        var createResult = await userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            return AuthResult.Failure(
                "registration_failed",
                createResult.Errors.Select(e => e.Description).ToArray());
        }

        await EnsureRoleExistsAsync(Roles.Consumer);
        var roleResult = await userManager.AddToRoleAsync(user, Roles.Consumer);
        if (!roleResult.Succeeded)
        {
            return AuthResult.Failure(
                "role_assignment_failed",
                roleResult.Errors.Select(e => e.Description).ToArray());
        }

        var response = await IssueTokensAsync(user, [Roles.Consumer], cancellationToken);
        return AuthResult.Success(response);
    }

    public async Task<AuthResult> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            return AuthResult.Failure("invalid_credentials", "Invalid email or password.");
        }

        if (await userManager.IsLockedOutAsync(user))
        {
            return AuthResult.Failure("account_locked", "Account is temporarily locked due to failed sign-in attempts.");
        }

        var passwordValid = await userManager.CheckPasswordAsync(user, request.Password);
        if (!passwordValid)
        {
            await userManager.AccessFailedAsync(user);
            return AuthResult.Failure("invalid_credentials", "Invalid email or password.");
        }

        await userManager.ResetAccessFailedCountAsync(user);
        var roles = (await userManager.GetRolesAsync(user)).ToList();
        var response = await IssueTokensAsync(user, roles, cancellationToken);
        return AuthResult.Success(response);
    }

    public async Task<AuthResult> RefreshAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var now = DateTime.UtcNow;
        var tokenHash = jwtTokenService.HashToken(request.RefreshToken);

        var existingToken = await dbContext.RefreshTokens
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

        if (existingToken is null)
        {
            return AuthResult.Failure("invalid_refresh_token", "Refresh token is invalid.");
        }

        if (existingToken.RevokedAtUtc is not null)
        {
            // Reuse detection: revoke any remaining active tokens for this user.
            var activeTokens = await dbContext.RefreshTokens
                .Where(t => t.UserId == existingToken.UserId && t.RevokedAtUtc == null)
                .ToListAsync(cancellationToken);

            foreach (var active in activeTokens)
            {
                active.RevokedAtUtc = now;
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            return AuthResult.Failure("revoked_refresh_token", "Refresh token has already been revoked.");
        }

        if (existingToken.IsExpired(now))
        {
            return AuthResult.Failure("expired_refresh_token", "Refresh token has expired.");
        }

        var user = await userManager.FindByIdAsync(existingToken.UserId.ToString());
        if (user is null)
        {
            return AuthResult.Failure("invalid_refresh_token", "User account was not found.");
        }

        var (rawRefresh, newHash, refreshExpires) = jwtTokenService.GenerateRefreshToken();
        existingToken.RevokedAtUtc = now;
        existingToken.ReplacedByTokenHash = newHash;

        dbContext.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = newHash,
            CreatedAtUtc = now,
            ExpiresAtUtc = refreshExpires
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        var roles = (await userManager.GetRolesAsync(user)).ToList();
        var (accessToken, accessExpires) = jwtTokenService.GenerateAccessToken(user, roles);

        return AuthResult.Success(new AuthResponse(
            accessToken,
            accessExpires,
            rawRefresh,
            refreshExpires,
            new UserProfileDto(user.Id, user.Email ?? string.Empty, user.DisplayName, roles)));
    }

    public async Task<bool> LogoutAsync(
        Guid userId,
        LogoutRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var tokenHash = jwtTokenService.HashToken(request.RefreshToken);
        var token = await dbContext.RefreshTokens
            .FirstOrDefaultAsync(
                t => t.TokenHash == tokenHash && t.UserId == userId,
                cancellationToken);

        if (token is null)
            return false;

        if (token.RevokedAtUtc is null)
        {
            token.RevokedAtUtc = DateTime.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return true;
    }

    public async Task<UserProfileDto?> GetProfileAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
            return null;

        var roles = (await userManager.GetRolesAsync(user)).ToList();
        return new UserProfileDto(user.Id, user.Email ?? string.Empty, user.DisplayName, roles);
    }

    private async Task EnsureRoleExistsAsync(string roleName)
    {
        if (!await roleManager.RoleExistsAsync(roleName))
        {
            await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
        }
    }

    private async Task<AuthResponse> IssueTokensAsync(
        ApplicationUser user,
        IReadOnlyList<string> roles,
        CancellationToken cancellationToken)
    {
        var (accessToken, accessExpires) = jwtTokenService.GenerateAccessToken(user, roles);
        var (rawRefresh, refreshHash, refreshExpires) = jwtTokenService.GenerateRefreshToken();

        dbContext.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshHash,
            CreatedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = refreshExpires
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        return new AuthResponse(
            accessToken,
            accessExpires,
            rawRefresh,
            refreshExpires,
            new UserProfileDto(user.Id, user.Email ?? string.Empty, user.DisplayName, roles));
    }
}
