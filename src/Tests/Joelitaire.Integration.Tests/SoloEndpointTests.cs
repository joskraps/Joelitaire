using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace Joelitaire.Integration.Tests;

[Collection(ApiCollection.Name)]
public sealed class SoloEndpointTests(ApiFixture fixture)
{
    [SqlServerFact]
    public async Task Move_receipts_are_idempotent_and_results_are_owned_by_the_player()
    {
        using var player = fixture.CreatePlayerClient();
        using var other = fixture.CreatePlayerClient();
        await player.RegisterAsync();
        await other.RegisterAsync();

        await player.PostAsJsonAsync("/api/solo/", new { drawCount = 2 }).StatusAsync(HttpStatusCode.BadRequest);
        var game = await (await player.PostAsJsonAsync("/api/solo/", new { drawCount = 3, timerMinutes = 10 }))
            .JsonAsync(HttpStatusCode.Created);
        var gameUrl = "/api/solo/" + game.GetProperty("id").GetGuid();
        var actions = gameUrl + "/actions";
        await other.GetAsync(gameUrl).StatusAsync(HttpStatusCode.NotFound);
        await player.GetAsync(gameUrl).StatusAsync(HttpStatusCode.OK);
        await player.PostAsJsonAsync(actions, new { commandId = Guid.NewGuid(), expectedVersion = 0, action = "undo" })
            .StatusAsync(HttpStatusCode.BadRequest);

        var commandId = Guid.NewGuid();
        var draw = new { commandId, expectedVersion = 0, action = "draw" };
        await other.PostAsJsonAsync(actions, draw).StatusAsync(HttpStatusCode.NotFound);
        await player.PostAsJsonAsync(actions, new { commandId = Guid.Empty, expectedVersion = 0, action = "draw" })
            .StatusAsync(HttpStatusCode.BadRequest);
        var after = await (await player.PostAsJsonAsync(actions, draw)).JsonAsync();
        var retry = await (await player.PostAsJsonAsync(actions, draw)).JsonAsync();
        Assert.Equal(21, after.GetProperty("stockCount").GetInt32());
        Assert.Equal(after.GetRawText(), retry.GetRawText());
        await player.PostAsJsonAsync(actions, new { commandId, expectedVersion = 0, action = "undo" })
            .StatusAsync(HttpStatusCode.BadRequest);
        await player.PostAsJsonAsync(actions, new { commandId = Guid.NewGuid(), expectedVersion = 0, action = "draw" })
            .StatusAsync(HttpStatusCode.Conflict);
        await player.PostAsJsonAsync(actions, new { commandId = Guid.NewGuid(), expectedVersion = 1, action = "invalid" })
            .StatusAsync(HttpStatusCode.BadRequest);
        var undone = await (await player.PostAsJsonAsync(actions, new { commandId = Guid.NewGuid(), expectedVersion = 1, action = "undo" })).JsonAsync();
        Assert.Equal(24, undone.GetProperty("stockCount").GetInt32());
        var ended = await (await player.PostAsJsonAsync(actions, new { commandId = Guid.NewGuid(), expectedVersion = 2, action = "concede" })).JsonAsync();
        Assert.Equal("lost", ended.GetProperty("outcome").GetString());
        await player.PostAsJsonAsync(actions, new { commandId = Guid.NewGuid(), expectedVersion = 3, action = "draw" })
            .StatusAsync(HttpStatusCode.BadRequest);

        await player.GetAsync("/api/profile").StatusAsync(HttpStatusCode.OK);
        await player.GetAsync("/api/profile/top-scores").StatusAsync(HttpStatusCode.OK);
        await player.GetAsync("/api/profile/solo-history").StatusAsync(HttpStatusCode.OK);
        await other.GetAsync("/api/profile/solo-history?page=0").StatusAsync(HttpStatusCode.BadRequest);
    }

    [SqlServerFact]
    public async Task Daily_and_weekly_resume_the_same_active_run_and_keep_results_in_their_own_ladders()
    {
        using var player = fixture.CreatePlayerClient();
        await player.RegisterAsync();
        var daily = "/api/solo/daily/";
        var weekly = "/api/solo/weekly/";
        await player.GetAsync(daily).StatusAsync(HttpStatusCode.OK);
        await player.GetAsync(weekly).StatusAsync(HttpStatusCode.OK);
        var start = await (await player.PostAsJsonAsync(daily, new { })).JsonAsync();
        var id = start.GetProperty("gameId").GetGuid();
        var existing = await (await player.PostAsJsonAsync(weekly, new { })).JsonAsync();
        Assert.Equal(id, existing.GetProperty("gameId").GetGuid());
        await player.GetAsync(daily + id).StatusAsync(HttpStatusCode.OK);
        await player.GetAsync(weekly + id).StatusAsync(HttpStatusCode.NotFound);
        await player.PostAsJsonAsync(daily + id + "/actions", new { commandId = Guid.NewGuid(), expectedVersion = 0, action = "concede" })
            .StatusAsync(HttpStatusCode.OK);
        await player.PostAsJsonAsync(daily, new { }).StatusAsync(HttpStatusCode.Conflict);
        await player.GetAsync("/api/profile/daily-solo").StatusAsync(HttpStatusCode.OK);

        var weeklyStart = await (await player.PostAsJsonAsync(weekly, new { })).JsonAsync();
        var weeklyId = weeklyStart.GetProperty("gameId").GetGuid();
        Assert.NotEqual(id, weeklyId);
        await player.GetAsync(weekly + weeklyId).StatusAsync(HttpStatusCode.OK);
        await player.PostAsJsonAsync(weekly + weeklyId + "/actions", new { commandId = Guid.NewGuid(), expectedVersion = 0, action = "concede" })
            .StatusAsync(HttpStatusCode.OK);
        await player.GetAsync("/api/profile/weekly-solo").StatusAsync(HttpStatusCode.OK);
    }
}
