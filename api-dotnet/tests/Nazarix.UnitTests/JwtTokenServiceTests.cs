using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Nazarix.Domain;
using Nazarix.Infrastructure.Identity;

namespace Nazarix.UnitTests;

public sealed class JwtTokenServiceTests
{
    [Fact]
    public void GenerateAccessToken_IncludesIdentityAndRoleClaimsAndValidSignature()
    {
        var options = Options.Create(new JwtOptions
        {
            Issuer = "Nazarix.Api",
            Audience = "Nazarix.Web",
            SigningKey = "TestSigningKey_AtLeast32BytesLong_ForUnitTests!",
            AccessTokenMinutes = 15,
            RefreshTokenDays = 7
        });
        var service = new JwtTokenService(options);

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = "consumer@example.com",
            UserName = "consumer@example.com",
            DisplayName = "Nazarix Tester"
        };

        var (token, expiresAt) = service.GenerateAccessToken(user, [Roles.Consumer]);

        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.True(expiresAt > DateTime.UtcNow);

        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        var principal = handler.ValidateToken(
            token,
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = "Nazarix.Api",
                ValidateAudience = true,
                ValidAudience = "Nazarix.Web",
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(options.Value.SigningKey)),
                ClockSkew = TimeSpan.Zero
            },
            out _);

        Assert.Equal(user.Id.ToString(), principal.FindFirstValue(JwtRegisteredClaimNames.Sub));
        Assert.Equal(Roles.Consumer, principal.FindFirstValue(ClaimTypes.Role));
    }

    [Fact]
    public void GenerateRefreshToken_HashesOpaqueTokenDeterministically()
    {
        var service = new JwtTokenService(Options.Create(new JwtOptions
        {
            SigningKey = "TestSigningKey_AtLeast32BytesLong_ForUnitTests!",
            RefreshTokenDays = 7
        }));

        var (raw1, hash1, exp1) = service.GenerateRefreshToken();
        var (raw2, hash2, _) = service.GenerateRefreshToken();

        Assert.NotEqual(raw1, raw2);
        Assert.NotEqual(raw1, hash1);
        Assert.NotEqual(hash1, hash2);
        Assert.Equal(hash1, service.HashToken(raw1));
        Assert.True(exp1 > DateTime.UtcNow.AddDays(6));
    }
}
