using System.Security.Claims;
using CCOS.Data;
using CCOS.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CCOS.Api.Authorization;

/// <summary>
/// Adds the person's name to their sign-in (CAR-122), so the API can save who removed something
/// or changed an order without looking them up on every save. Identity calls this when someone
/// logs in and when their token is refreshed.
/// </summary>
public sealed class AppUserClaimsPrincipalFactory(
    UserManager<AppUser> userManager,
    RoleManager<IdentityRole> roleManager,
    IOptions<IdentityOptions> options,
    AppDbContext db)
    : UserClaimsPrincipalFactory<AppUser, IdentityRole>(userManager, roleManager, options)
{
    /// <summary>The claim that holds the person's first and last name.</summary>
    public static string DisplayNameClaim => "ccos_display_name";

    /// <inheritdoc />
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(AppUser user)
    {
        ClaimsIdentity identity = await base.GenerateClaimsAsync(user);

        var customer = await db.Customers
            .AsNoTracking()
            .Where(candidate => candidate.CustomerId == user.CustomerId)
            .Select(candidate => new { candidate.FirstName, candidate.LastName })
            .FirstOrDefaultAsync();
        string name = $"{customer?.FirstName} {customer?.LastName}".Trim();
        if (name.Length > 0)
        {
            identity.AddClaim(new Claim(DisplayNameClaim, name));
        }

        return identity;
    }
}
