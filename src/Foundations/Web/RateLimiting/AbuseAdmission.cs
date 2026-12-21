using System.Threading.RateLimiting;

namespace Joelitaire.Foundations.Web;

public sealed class AbuseAdmission : IDisposable
{
    private readonly PartitionedRateLimiter<string> registration;
    private readonly PartitionedRateLimiter<string> friendRequests = CreateLimiter(3);

    public AbuseAdmission(IConfiguration configuration)
    {
        var permits = configuration.GetValue("AbuseProtection:RegistrationPermitLimit", 5);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(permits);
        registration = CreateLimiter(permits);
    }

    public IResult? CheckRegistration(HttpContext context) =>
        Check(context, registration, AccountRateLimit.AddressKey(context.Connection.RemoteIpAddress, useNetwork: true));

    public IResult? CheckFriendRequest(HttpContext context, string player, string friend) =>
        Check(context, friendRequests, $"{player}:{friend.ToUpperInvariant()}");

    private static IResult? Check(HttpContext context, PartitionedRateLimiter<string> limiter, string key)
    {
        using var lease = limiter.AttemptAcquire(key);
        if (lease.IsAcquired) return null;
        AccountRateLimit.WriteRetryAfter(context, lease, TimeSpan.FromMinutes(10));
        return Results.StatusCode(StatusCodes.Status429TooManyRequests);
    }

    private static PartitionedRateLimiter<string> CreateLimiter(int permits) =>
        PartitionedRateLimiter.Create<string, string>(key => RateLimitPartition.GetSlidingWindowLimiter(key, _ =>
            new SlidingWindowRateLimiterOptions
            {
                PermitLimit = permits,
                Window = TimeSpan.FromMinutes(10),
                SegmentsPerWindow = 10,
                QueueLimit = 0,
            }));

    public void Dispose()
    {
        registration.Dispose();
        friendRequests.Dispose();
    }
}
