using System.Security.Claims;
using CCOS.Data;

namespace CCOS.Api.Authorization;

/// <summary>
/// Who is making the current API request (CAR-122): the signed-in person's name from their sign-in,
/// or their email for a sign-in made before names were added. Null when no one is signed in.
/// </summary>
public sealed class HttpActorName(IHttpContextAccessor httpContextAccessor) : IActorName
{
    /// <inheritdoc />
    public string? Name
    {
        get
        {
            ClaimsPrincipal? user = httpContextAccessor.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated != true)
            {
                return null;
            }

            return user.FindFirstValue(AppUserClaimsPrincipalFactory.DisplayNameClaim) ?? user.Identity.Name;
        }
    }
}
