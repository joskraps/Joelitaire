using System.Reflection;
using Joelitaire.Foundations.Caching;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using Xunit;

namespace Joelitaire.Foundations.Tests;

public sealed class CacheTests
{
    [Fact]
    public async Task Tagged_values_are_cached_and_reloaded_after_invalidation()
    {
        var services = new ServiceCollection().AddLogging();
        services.AddJoelitaireCache(new ConfigurationManager(), "Test");
        await using var provider = services.BuildServiceProvider();
        var cache = provider.GetRequiredService<AppCache>();
        var loads = 0;
        ValueTask<int> Load(CancellationToken _) => ValueTask.FromResult(++loads);

        Assert.Equal(1, await cache.GetAsync("key", Load, ["scoreboard"]));
        Assert.Equal(1, await cache.GetAsync("key", Load, ["scoreboard"]));
        await cache.InvalidateTagAsync("unrelated");
        Assert.Equal(1, await cache.GetAsync("key", Load, ["scoreboard"]));
        await cache.InvalidateTagAsync("scoreboard");
        Assert.Equal(2, await cache.GetAsync("key", Load, ["scoreboard"]));
    }

    [Fact]
    public async Task Redis_configuration_registers_shared_connection_and_health_check()
    {
        var services = new ServiceCollection().AddLogging();
        var configuration = new ConfigurationManager
        {
            ["ConnectionStrings:cache"] = "localhost:6379",
            ["Cache:Prefix"] = "integration:",
        };
        services.AddJoelitaireCache(configuration, "Test");
        Assert.Contains(services, service => service.ServiceType == typeof(IConnectionMultiplexer) && service.Lifetime == ServiceLifetime.Singleton);
        var pingCount = 0;
        var database = DispatchProxy.Create<IDatabase, RedisStub>();
        ((RedisStub)(object)database).Call = name =>
        {
            Assert.Equal("PingAsync", name);
            pingCount++;
            return Task.FromResult(TimeSpan.FromMilliseconds(2));
        };
        var connection = DispatchProxy.Create<IConnectionMultiplexer, RedisStub>();
        ((RedisStub)(object)connection).Call = name =>
        {
            Assert.Equal("GetDatabase", name);
            return database;
        };
        services.AddSingleton(connection);
        using var provider = services.BuildServiceProvider();
        var checks = provider.GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value.Registrations;
        Assert.Contains(checks, check => check.Name == "redis");
        var options = provider.GetRequiredService<IOptions<Microsoft.Extensions.Caching.StackExchangeRedis.RedisCacheOptions>>().Value;
        Assert.Same(connection, await options.ConnectionMultiplexerFactory!());
        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync();
        Assert.Equal(HealthStatus.Healthy, report.Entries["redis"].Status);
        Assert.Equal(1, pingCount);
    }

    public class RedisStub : DispatchProxy
    {
        internal Func<string, object?> Call { get; set; } = null!;

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) =>
            targetMethod?.Name == "Dispose" ? null : Call(targetMethod!.Name);
    }

    [Theory]
    [InlineData("Prefix", "a b")]
    [InlineData("Prefix", "key{tag}")]
    [InlineData("Expiration", "00:00:01")]
    [InlineData("LocalExpiration", "00:00:00")]
    [InlineData("MaximumKeyLength", "0")]
    [InlineData("MaximumPayloadBytes", "0")]
    public void Invalid_cache_options_fail_at_startup(string setting, string value)
    {
        var configuration = new ConfigurationManager { ["Cache:" + setting] = value };
        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddJoelitaireCache(configuration, "Test"));
    }
}
