using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace DevBoard.Api.Services;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? principal.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(value, out var userId))
        {
            throw new UnauthorizedAccessException("The access token does not contain a valid user identifier.");
        }

        return userId;
    }
}
