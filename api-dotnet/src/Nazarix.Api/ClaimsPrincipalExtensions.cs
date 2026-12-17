using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Nazarix.Api;

public static class ClaimsPrincipalExtensions
{
    public static bool TryGetOwnerId(this ClaimsPrincipal user, out Guid ownerId)
    {
        var raw = user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? user.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return Guid.TryParse(raw, out ownerId);
    }
}
