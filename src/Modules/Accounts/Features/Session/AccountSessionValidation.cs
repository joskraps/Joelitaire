using System.Security.Claims;
using Joelitaire.Foundations.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Accounts;

internal static class AccountSessionValidation
{
    internal static void AddAccountSessionValidation(this IServiceCollection services)
    {
        services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            options.Events.OnTokenValidated = async context =>
            {
                var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<IdentityUser>>();
                if (!await IsCurrentAsync(context.Principal!, users, context.HttpContext.RequestAborted))
                    context.Fail("The account session is no longer valid.");
            });
    }

    internal static async Task<bool> IsCurrentAsync(ClaimsPrincipal principal, UserManager<IdentityUser> users,
        CancellationToken cancellation)
    {
        var stamp = principal.FindFirstValue(PlayerSession.StampClaim);
        var id = PlayerSession.UserId(principal);
        return !string.IsNullOrEmpty(stamp) && !string.IsNullOrEmpty(id) &&
            await users.Users.AsNoTracking().AnyAsync(user => user.Id == id && user.SecurityStamp == stamp, cancellation);
    }
}
