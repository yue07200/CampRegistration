using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using CampRegistration.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

namespace CampRegistration.Data;

public static class AccountSession
{
    private const string VersionClaim = "camp:password-version";

    private static string PasswordVersion(AppUser user) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(user.PasswordHash)));

    public static bool MatchesPasswordVersion(ClaimsPrincipal? principal, AppUser user) =>
        principal?.FindFirstValue(VersionClaim) == PasswordVersion(user);

    public static ClaimsPrincipal CreatePrincipal(AppUser user) => new(new ClaimsIdentity(
        new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new Claim(ClaimTypes.Name, user.Name),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim(VersionClaim, PasswordVersion(user))
        }, CookieAuthenticationDefaults.AuthenticationScheme));

    public static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        var userId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        var db = context.HttpContext.RequestServices.GetRequiredService<CampDbContext>();
        var user = int.TryParse(userId, out var id)
            ? await db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == id)
            : null;

        if (context.Principal is null || user is null || !user.IsActive
            || !MatchesPasswordVersion(context.Principal, user))
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return;
        }

        if (context.Principal.Identity?.Name != user.Name
            || context.Principal.FindFirstValue(ClaimTypes.Role) != user.Role)
        {
            context.ReplacePrincipal(CreatePrincipal(user));
            context.ShouldRenew = true;
        }
    }
}
