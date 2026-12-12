using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using StackExchange.Redis;

namespace Joelitaire.Foundations.Caching;

public static class CacheFoundation
{
    public const string Instrumentation = "Joelitaire.Caching";

    public static void AddJoelitaireCache(this IServiceCollection services, IConfiguration configuration, string environment)
    {
        var options = configuration.GetSection("Cache").Get<CacheOptions>() ?? new CacheOptions();
        var prefix = options.Prefix ?? $"joelitaire:{environment.ToLowerInvariant()}:";
        if (string.IsNullOrWhiteSpace(prefix) || prefix.Any(character =>
                char.IsWhiteSpace(character) || character is '{' or '}') ||
            options.LocalExpiration <= TimeSpan.Zero || options.Expiration < options.LocalExpiration ||
            options.MaximumKeyLength < 1 || options.MaximumPayloadBytes < 1)
            throw new InvalidOperationException("Invalid cache configuration.");

        var connection = configuration.GetConnectionString("cache");
        if (!string.IsNullOrWhiteSpace(connection))
        {
            services.AddSingleton<IConnectionMultiplexer>(_ =>
            {
                var redis = ConfigurationOptions.Parse(connection);
                redis.AbortOnConnectFail = false;
                redis.Ssl = options.UseTls ?? redis.Ssl;
                return ConnectionMultiplexer.Connect(redis);
            });
            services.AddStackExchangeRedisCache(redis => redis.InstanceName = prefix);
            services.AddOptions<Microsoft.Extensions.Caching.StackExchangeRedis.RedisCacheOptions>()
                .Configure<IConnectionMultiplexer>((redis, shared) =>
                    redis.ConnectionMultiplexerFactory = () => Task.FromResult(shared));
            services.AddHealthChecks().AddCheck<RedisHealth>("redis");
        }


        services.AddHybridCache(cache =>
        {
            cache.MaximumKeyLength = options.MaximumKeyLength;
            cache.MaximumPayloadBytes = options.MaximumPayloadBytes;
            cache.DefaultEntryOptions = new()
            {
                Expiration = options.Expiration,
                LocalCacheExpiration = options.LocalExpiration
            };
        });
        services.AddSingleton(provider => new AppCache(provider.GetRequiredService<HybridCache>(), prefix));
    }
}
