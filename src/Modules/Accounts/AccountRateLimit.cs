using Joelitaire.Foundations.Web;
using Microsoft.AspNetCore.RateLimiting;

namespace Joelitaire.Modules.Accounts;

internal static class AccountRateLimit
{
    internal const string PolicyName = "accounts";

    internal static void AddAccountRateLimits(this IServiceCollection services)
    {
        services.AddSingleton<RegistrationAdmission>();
        services.Configure<RateLimiterOptions>(options => options.AddPolicy(PolicyName, context =>
            WebRateLimits.FixedWindow(WebRateLimits.AddressKey(context.Connection.RemoteIpAddress), 20, TimeSpan.FromMinutes(1))));
    }
}
