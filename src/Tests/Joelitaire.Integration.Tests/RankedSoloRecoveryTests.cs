using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace Joelitaire.Integration.Tests;

[Collection(ApiCollection.Name)]
public sealed class RankedSoloRecoveryTests(ApiFixture fixture)
{
    [SqlServerFact]
    public async Task Expiry_worker_settles_a_timeout_and_restores_a_voided_ranked_attempt()
    {
        var clock = new AdvancingClock();
        using var server = fixture.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.Replace(ServiceDescriptor.Singleton<TimeProvider>(clock))));
        using var client = server.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://joelitaire.test") });
        client.DefaultRequestHeaders.Add("X-Joelitaire-Request", "1");
        await client.RegisterAsync();

        var standard = await (await client.PostAsJsonAsync("/api/solo/", new { drawCount = 1, timerMinutes = 1 }))
            .JsonAsync(HttpStatusCode.Created);
        var gameUrl = "/api/solo/" + standard.GetProperty("id").GetGuid();
        clock.Advance(TimeSpan.FromMinutes(2));
        var idle = await (await client.GetAsync(gameUrl)).JsonAsync();
        Assert.Equal(JsonValueKind.Null, idle.GetProperty("deadline").ValueKind);
        Assert.Equal("inProgress", idle.GetProperty("outcome").GetString());
        var drawn = await (await client.PostAsJsonAsync(gameUrl + "/actions",
            new { commandId = Guid.NewGuid(), expectedVersion = 0, action = "draw" })).JsonAsync();
        Assert.Equal(clock.GetUtcNow().AddMinutes(1), drawn.GetProperty("deadline").GetDateTimeOffset());
        clock.Advance(TimeSpan.FromMinutes(2));
        var history = await AwaitHistoryAsync(client, "/api/profile/solo-history");
        var timed = Assert.Single(history.EnumerateArray());
        Assert.Equal(standard.GetProperty("id").GetGuid(), timed.GetProperty("id").GetGuid());
        Assert.True(timed.GetProperty("timedOut").GetBoolean());

        const string daily = "/api/solo/daily/";
        var started = await (await client.PostAsJsonAsync(daily, new { })).JsonAsync();
        var original = started.GetProperty("gameId").GetGuid();
        var ranked = await (await client.GetAsync(daily + original)).JsonAsync();
        var deadline = clock.GetUtcNow().AddMinutes(10);
        Assert.Equal(deadline, ranked.GetProperty("deadline").GetDateTimeOffset());
        clock.Advance(TimeSpan.FromMinutes(1));
        var resumed = await (await client.PostAsJsonAsync(daily, new { })).JsonAsync();
        Assert.Equal(original, resumed.GetProperty("gameId").GetGuid());
        var firstMove = await (await client.PostAsJsonAsync(daily + original + "/actions",
            new { commandId = Guid.NewGuid(), expectedVersion = 0, action = "draw" })).JsonAsync();
        Assert.Equal(deadline, firstMove.GetProperty("deadline").GetDateTimeOffset());
        await using (var sql = new SqlConnection(fixture.ConnectionString))
        {
            await sql.OpenAsync();
            await using var corrupt = sql.CreateCommand();
            corrupt.CommandText = "UPDATE dbo.SoloGames SET [State] = N'{' WHERE Id = @id;";
            corrupt.Parameters.Add("@id", System.Data.SqlDbType.UniqueIdentifier).Value = original;
            Assert.Equal(1, await corrupt.ExecuteNonQueryAsync());
        }
        clock.Advance(TimeSpan.FromMinutes(11));
        var rankedHistory = await AwaitHistoryAsync(client, "/api/profile/daily-solo");
        Assert.Equal("void", Assert.Single(rankedHistory.EnumerateArray()).GetProperty("outcome").GetString());
        var replacement = await (await client.PostAsJsonAsync(daily, new { })).JsonAsync();
        Assert.NotEqual(original, replacement.GetProperty("gameId").GetGuid());
    }

    private static async Task<JsonElement> AwaitHistoryAsync(HttpClient client, string endpoint)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        while (true)
        {
            var history = await (await client.GetAsync(endpoint, timeout.Token)).JsonAsync();
            var entries = history.GetProperty("games");
            if (entries.GetArrayLength() > 0) return entries;
            await Task.Delay(100, timeout.Token);
        }
    }

    private sealed class AdvancingClock : TimeProvider
    {
        private readonly DateTimeOffset start = new(DateTime.UtcNow.Date.AddDays(1).AddHours(12), TimeSpan.Zero);
        private long offset;
        public override DateTimeOffset GetUtcNow() => start.AddTicks(Interlocked.Read(ref offset));
        internal void Advance(TimeSpan value) => Interlocked.Add(ref offset, value.Ticks);
    }
}
