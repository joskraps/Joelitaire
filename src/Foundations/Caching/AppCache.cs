using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.Extensions.Caching.Hybrid;

namespace Joelitaire.Foundations.Caching;

public sealed class AppCache(HybridCache cache, string prefix)
{
    private static readonly ActivitySource Activities = new(CacheFoundation.Instrumentation);
    private static readonly Meter Meter = new(CacheFoundation.Instrumentation);
    private static readonly Counter<long> Operations = Meter.CreateCounter<long>("cache.operations");
    private static readonly Counter<long> Loads = Meter.CreateCounter<long>("cache.factory.loads");

    public async ValueTask<T> GetAsync<T>(string key, Func<CancellationToken, ValueTask<T>> factory,
        IEnumerable<string>? tags = null, CancellationToken cancellation = default)
    {
        using var activity = Activities.StartActivity("cache.get");
        Operations.Add(1, new KeyValuePair<string, object?>("operation", "get"));
        return await cache.GetOrCreateAsync(prefix + key, token =>
        {
            Loads.Add(1);
            return factory(token);
        }, tags: tags?.Select(tag => prefix + tag), cancellationToken: cancellation);
    }

    public async ValueTask InvalidateTagAsync(string tag, CancellationToken cancellation = default)
    {
        using var activity = Activities.StartActivity("cache.invalidate");
        Operations.Add(1, new KeyValuePair<string, object?>("operation", "invalidate"));
        await cache.RemoveByTagAsync(prefix + tag, cancellation);
    }
}
