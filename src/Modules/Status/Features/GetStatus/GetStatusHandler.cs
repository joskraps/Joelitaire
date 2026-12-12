using Joelitaire.Foundations.Caching;
using Mediator;

namespace Joelitaire.Modules.Status;

public sealed class GetStatusHandler(AppCache cache) : IQueryHandler<GetStatusQuery, StatusResponse>
{
    public async ValueTask<StatusResponse> Handle(GetStatusQuery query, CancellationToken cancellation)
    {
        // Reachability stays independent of Redis health. Cache the static response as a best-effort read.
        try
        {
            return await cache.GetAsync("api:status", _ => ValueTask.FromResult(new StatusResponse("available")),
                tags: ["status"], cancellation: cancellation).ConfigureAwait(false);
        }
        catch (StackExchange.Redis.RedisException)
        {
            return new StatusResponse("available");
        }
    }
}
