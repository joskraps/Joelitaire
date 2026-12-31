using System.Threading.RateLimiting;

namespace Joelitaire.Foundations.Web;

public sealed class SlidingWindowAdmission(int permits, TimeSpan window, int segments) : IDisposable
{
    private readonly PartitionedRateLimiter<string> limiter =
        PartitionedRateLimiter.Create<string, string>(key => RateLimitPartition.GetSlidingWindowLimiter(key, _ =>
            new SlidingWindowRateLimiterOptions
            {
                PermitLimit = permits,
                Window = window,
                SegmentsPerWindow = segments,
                QueueLimit = 0,
            }));

    public IResult? Check(HttpContext context, string key)
    {
        using var lease = limiter.AttemptAcquire(key);
        if (lease.IsAcquired) return null;
        WebRateLimits.WriteRetryAfter(context, lease, window);
        return Results.StatusCode(StatusCodes.Status429TooManyRequests);
    }

    public void Dispose() => limiter.Dispose();
}
