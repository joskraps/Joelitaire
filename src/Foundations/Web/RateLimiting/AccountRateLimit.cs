using System.Globalization;
using System.Net;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Joelitaire.Foundations.Shared;
using Microsoft.AspNetCore.RateLimiting;

namespace Joelitaire.Foundations.Web;

public static class AccountRateLimit
{
    public const string PolicyName = "accounts";
    public const string SocialSearch = "social-search";
    public const string SocialSend = "social-send";
    public const string RankedQueue = "ranked-queue";
    public const string RoomAdmission = "room-admission";

    internal static void AddAccountRateLimit(this WebApplicationBuilder builder)
    {
        builder.Services.AddSingleton<AbuseAdmission>();
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = (context, _) =>
            {
                WriteRetryAfter(context.HttpContext, context.Lease, TimeSpan.FromMinutes(1));
                return ValueTask.CompletedTask;
            };
            options.AddPolicy(PolicyName, context => FixedWindow(AddressKey(context.Connection.RemoteIpAddress), 20));
            options.AddPolicy(SocialSearch, context => FixedWindow(PlayerKey(context), 30));
            options.AddPolicy(SocialSend, context => FixedWindow(PlayerKey(context), 20));
            options.AddPolicy(RankedQueue, context => FixedWindow(PlayerKey(context), 20));
            options.AddPolicy(RoomAdmission, context => FixedWindow(PlayerKey(context), 20));
        });
    }

    private static RateLimitPartition<string> FixedWindow(string key, int permits) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permits,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
        });

    private static string PlayerKey(HttpContext context) =>
        context.User.FindFirstValue(PlayerClaims.Subject) ?? AddressKey(context.Connection.RemoteIpAddress);

    internal static string AddressKey(IPAddress? address, bool useNetwork = false)
    {
        if (address is null) return "unknown";
        if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
        if (!useNetwork || address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetworkV6)
            return address.ToString();
        var bytes = address.GetAddressBytes();
        Array.Clear(bytes, 8, 8);
        return new IPAddress(bytes).ToString();
    }

    internal static void WriteRetryAfter(HttpContext context, RateLimitLease lease, TimeSpan window)
    {
        var retryAfter = lease.TryGetMetadata(MetadataName.RetryAfter, out var estimate) ? estimate : window;
        context.Response.Headers.RetryAfter = Math.Max(1, Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
    }
}
