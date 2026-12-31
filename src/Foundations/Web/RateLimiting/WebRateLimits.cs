using System.Globalization;
using System.Net;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Joelitaire.Foundations.Shared;
using Microsoft.AspNetCore.RateLimiting;

namespace Joelitaire.Foundations.Web;

public static class WebRateLimits
{
    internal static void AddWebRateLimits(this WebApplicationBuilder builder)
    {
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = (context, _) =>
            {
                WriteRetryAfter(context.HttpContext, context.Lease, TimeSpan.FromMinutes(1));
                return ValueTask.CompletedTask;
            };
        });
    }

    public static RateLimitPartition<string> FixedWindow(string key, int permits, TimeSpan window) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permits,
            Window = window,
            QueueLimit = 0,
        });

    public static string PlayerKey(HttpContext context) =>
        context.User.FindFirstValue(PlayerClaims.Subject) ?? AddressKey(context.Connection.RemoteIpAddress);

    public static string AddressKey(IPAddress? address, bool useNetwork = false)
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
