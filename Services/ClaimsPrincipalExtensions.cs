using System.Security.Claims;

namespace portfolio.Services;

public static class ClaimsPrincipalExtensions
{
    // The id of the signed-in user, or null when nobody is signed in
    public static long? GetUserId(this ClaimsPrincipal user)
    {
        var value = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        return long.TryParse(value, out var id)
            ? id
            : null;
    }
}
