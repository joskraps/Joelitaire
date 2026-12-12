using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Joelitaire.Foundations.Web;

public static class AccountRateLimit
{
    public const string PolicyName = "accounts";

    internal static void AddAccountRateLimit(this WebApplicationBuilder builder) =>
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(PolicyName, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 20,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));
        });
}
