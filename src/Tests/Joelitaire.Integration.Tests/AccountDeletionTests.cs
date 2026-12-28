using System.Data;
using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Joelitaire.Foundations.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Joelitaire.Integration.Tests;

public sealed class AccountDeletionTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    private const string DeletePath = "/api/account/delete";
    private const string SoloPath = "/api/solo/";
    private const string QueuePath = "/api/race/ranked/queue";
    private static object Deletion(string? password = ApiResponses.Password, string confirmation = "DELETE") =>
        new { confirmation, password };

    [SqlServerFact]
    public async Task Deletion_removes_identity_private_data_and_all_sessions_and_releases_username()
    {
        var username = "delete_" + Guid.NewGuid().ToString("N");
        using var player = fixture.CreatePlayerClient();
        using var otherSession = fixture.CreatePlayerClient();
        using var other = fixture.CreatePlayerClient();
        using var anonymous = fixture.CreatePlayerClient();
        await player.RegisterAsync(username);
        await other.RegisterAsync();
        var owner = await PlayerId(player);
        var otherId = await PlayerId(other);
        await otherSession.PostAsJsonAsync("/api/account/login", new { username, password = ApiResponses.Password }).StatusAsync(HttpStatusCode.OK);

        await anonymous.PostAsJsonAsync(DeletePath, Deletion()).StatusAsync(HttpStatusCode.Unauthorized);
        await player.PostAsJsonAsync(DeletePath, Deletion(confirmation: "DELETE ME")).StatusAsync(HttpStatusCode.BadRequest);
        await player.PostAsJsonAsync(DeletePath, Deletion("incorrect-long-password")).StatusAsync(HttpStatusCode.BadRequest);
        await player.GetAsync("/api/account/session").StatusAsync(HttpStatusCode.OK);

        var game = await (await player.PostAsJsonAsync(SoloPath, new { drawCount = 1 })).JsonAsync(HttpStatusCode.Created);
        var id = game.GetProperty("id").GetGuid();
        await player.PostAsJsonAsync(SoloPath + id + "/actions", new { commandId = Guid.NewGuid(), expectedVersion = 0, action = "concede" })
            .StatusAsync(HttpStatusCode.OK);
        await player.PostAsJsonAsync(SoloPath, new { drawCount = 3 }).StatusAsync(HttpStatusCode.Created);
        await other.PostAsJsonAsync(SoloPath, new { drawCount = 1 }).StatusAsync(HttpStatusCode.Created);
        await player.PostAsJsonAsync("/api/race/bot/", new { drawCount = 1, countdownMinutes = 10, difficulty = "quick" })
            .StatusAsync(HttpStatusCode.Created);
        await player.PostAsJsonAsync("/api/account/display-name", new { displayName = "to erase" }).StatusAsync(HttpStatusCode.OK);
        await player.PostAsync($"/api/social/friends/{otherId}/request", null).StatusAsync(HttpStatusCode.NoContent);
        await other.PostAsync($"/api/social/friends/{owner}/accept", null).StatusAsync(HttpStatusCode.NoContent);
        await player.PostAsync($"/api/social/friends/{otherId}/invite/coop", null).StatusAsync(HttpStatusCode.OK);
        await player.PostAsync("/api/social/presence", null).StatusAsync(HttpStatusCode.NoContent);

        await SeedAsync("""
            INSERT INTO [SoloBadgeAwards] ([OwnerId], [BadgeId], [GameId], [EarnedAt])
            VALUES (@player, 'first-win', @game, SYSDATETIMEOFFSET());
            """, owner, id);

        using var stream = await otherSession.GetAsync("/api/realtime/events", HttpCompletionOption.ResponseHeadersRead);
        Assert.Equal(HttpStatusCode.OK, stream.StatusCode);
        using var reader = new StreamReader(await stream.Content.ReadAsStreamAsync());
        Assert.NotNull(await reader.ReadLineAsync());

        var responses = await Task.WhenAll(player.PostAsJsonAsync(DeletePath, Deletion()), otherSession.PostAsJsonAsync(DeletePath, Deletion()));
        try
        {
            Assert.Single(responses, response => response.StatusCode == HttpStatusCode.NoContent);
            Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Unauthorized);
        }
        finally { foreach (var response in responses) response.Dispose(); }

        using var disconnected = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        try { await reader.ReadToEndAsync(disconnected.Token); }
        catch (IOException) { }
        catch (OperationCanceledException) when (!disconnected.IsCancellationRequested) { }
        Assert.False(disconnected.IsCancellationRequested);
        await player.GetAsync("/api/account/session").StatusAsync(HttpStatusCode.Unauthorized);
        await otherSession.GetAsync("/api/account/session").StatusAsync(HttpStatusCode.Unauthorized);
        await otherSession.GetAsync("/api/realtime/events", HttpCompletionOption.ResponseHeadersRead).StatusAsync(HttpStatusCode.Unauthorized);
        await other.GetAsync("/api/account/session").StatusAsync(HttpStatusCode.OK);
        await other.GetAsync("/api/social/search?username=" + username).StatusAsync(HttpStatusCode.NotFound);
        var social = await (await other.GetAsync("/api/social")).JsonAsync();
        Assert.Empty(social.GetProperty("friends").EnumerateArray());
        Assert.Empty(social.GetProperty("invitations").EnumerateArray());

        foreach (var query in new[] {
            "SELECT COUNT(*) FROM [AspNetUsers] WHERE [Id] = @player",
            "SELECT COUNT(*) FROM [AspNetUserClaims] WHERE [UserId] = @player",
            "SELECT COUNT(*) FROM [SoloGames] WHERE [OwnerId] = @player",
            "SELECT COUNT(*) FROM [SoloCommandReceipts] WHERE [GameId] = @game",
            "SELECT COUNT(*) FROM [SoloBadgeAwards] WHERE [OwnerId] = @player",
            "SELECT COUNT(*) FROM [EventOutbox] WHERE JSON_VALUE([Payload], '$.PlayerId') = @player",
            "SELECT COUNT(*) FROM [BotMatches] WHERE [OwnerId] = @player",
            "SELECT COUNT(*) FROM [Friendships] WHERE [SenderId] = @player OR [RecipientId] = @player",
            "SELECT COUNT(*) FROM [GameInvites] WHERE [SenderId] = @player OR [RecipientId] = @player",
            "SELECT COUNT(*) FROM [SocialPresence] WHERE [PlayerId] = @player"
        })
            Assert.Equal(0, await CountAsync(query, owner, id));
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM [SoloGames] WHERE [OwnerId] = @player", otherId, id));

        await anonymous.PostAsJsonAsync("/api/account/login", new { username, password = ApiResponses.Password }).StatusAsync(HttpStatusCode.Unauthorized);
        await anonymous.RegisterAsync(username);
        Assert.NotEqual(owner, await PlayerId(anonymous));
        await anonymous.GetAsync(SoloPath + id).StatusAsync(HttpStatusCode.NotFound);
    }

    [SqlServerFact]
    public async Task Deletion_preserves_completed_shared_results_voids_active_ranked_and_requeues_the_other_seat()
    {
        using var player = fixture.CreatePlayerClient();
        using var opponent = fixture.CreatePlayerClient();
        using var waiting = fixture.CreatePlayerClient();
        await player.RegisterAsync();
        await opponent.RegisterAsync();
        await waiting.RegisterAsync();
        var owner = await PlayerId(player);
        var opponentId = await PlayerId(opponent);
        var lobby = await (await player.PostAsJsonAsync("/api/race/rooms/", new { })).JsonAsync(HttpStatusCode.Created);
        var lobbyPath = "/api/race/rooms/" + lobby.GetProperty("id").GetGuid();
        await opponent.PostAsync(lobbyPath + "/join", null).StatusAsync(HttpStatusCode.OK);

        var coop = await StartCoopAsync(player, opponent, "coop");
        var competition = await StartCoopAsync(player, opponent, "competition");
        await ActionAsync(player, competition, 4, "pass");
        await ActionAsync(opponent, competition, 5, "pass");

        var exhibition = await StartExhibitionAsync(player, opponent);
        await WaitForBoardAsync(player, exhibition);
        await ActionAsync(player, exhibition, 0, "concede");
        await ActionAsync(opponent, exhibition, 0, "concede");
        var unfinishedExhibition = await StartExhibitionAsync(player, opponent);

        var ranked = await StartRankedAsync(player, opponent);
        // Create one settled-ranked result using the normal race engine.
        await player.PostAsJsonAsync(ranked + "/presence", new { }).StatusAsync(HttpStatusCode.NoContent);
        await opponent.PostAsJsonAsync(ranked + "/presence", new { }).StatusAsync(HttpStatusCode.NoContent);
        await WaitForBoardAsync(player, ranked);
        await player.PostAsJsonAsync(ranked + "/actions", new { commandId = Guid.NewGuid(), expectedVersion = 0, action = "concede" })
            .StatusAsync(HttpStatusCode.OK);
        await opponent.PostAsJsonAsync(ranked + "/actions", new { commandId = Guid.NewGuid(), expectedVersion = 0, action = "concede" })
            .StatusAsync(HttpStatusCode.OK);
        var active = await StartRankedAsync(player, opponent);

        await player.PostAsJsonAsync(DeletePath, Deletion()).StatusAsync(HttpStatusCode.NoContent);
        await opponent.GetAsync(lobbyPath).StatusAsync(HttpStatusCode.NotFound);
        await opponent.GetAsync(unfinishedExhibition).StatusAsync(HttpStatusCode.NotFound);
        var exhibitionHistory = await (await opponent.GetAsync("/api/profile/player-races")).JsonAsync();
        var retained = Assert.Single(exhibitionHistory.GetProperty("games").EnumerateArray());
        Assert.Equal("Deleted player", retained.GetProperty("opponent").GetString());
        Assert.Equal("draw", retained.GetProperty("winner").GetString());
        var abandoned = await (await opponent.GetAsync(coop)).JsonAsync();
        Assert.Equal("abandoned", abandoned.GetProperty("status").GetString());
        var finished = await (await opponent.GetAsync(competition)).JsonAsync();
        Assert.Equal("draw", finished.GetProperty("status").GetString());
        var voided = await (await opponent.GetAsync(active)).JsonAsync();
        Assert.Equal("void", voided.GetProperty("winner").GetString());
        var history = await (await opponent.GetAsync("/api/profile/ranked-races")).JsonAsync();
        Assert.Equal(2, history.GetProperty("games").GetArrayLength());
        var standings = await (await opponent.GetAsync("/api/race/ranked/standings")).JsonAsync();
        var rows = standings.GetProperty("standings").EnumerateArray().ToArray();
        Assert.DoesNotContain(rows, row => row.GetProperty("displayName").GetString() == "Player");
        Assert.Contains(rows, row => row.GetProperty("isYou").GetBoolean() && row.GetProperty("points").GetInt32() == 1);
        Assert.Equal(0, await CountAsync("SELECT COUNT(*) FROM [RaceRooms] WHERE [HostId] = @player OR [GuestId] = @player", owner, Guid.Empty));
        Assert.Equal(0, await CountAsync("SELECT COUNT(*) FROM [CoopRooms] WHERE [HostId] = @player OR [GuestId] = @player", owner, Guid.Empty));

        // Removing the remaining participant erases now-unowned historical records too.
        await opponent.PostAsJsonAsync(DeletePath, Deletion()).StatusAsync(HttpStatusCode.NoContent);
        Assert.Equal(0, await CountAsync("SELECT COUNT(*) FROM [RaceRooms] WHERE [HostId] = @player OR [GuestId] = @player", opponentId, Guid.Empty));
        Assert.Equal(0, await CountAsync("SELECT COUNT(*) FROM [CoopRooms] WHERE [HostId] = @player OR [GuestId] = @player", opponentId, Guid.Empty));
        await waiting.GetAsync("/api/account/session").StatusAsync(HttpStatusCode.OK);
    }

    [SqlServerFact]
    public async Task Deleting_a_player_with_a_ready_offer_returns_the_other_player_to_waiting()
    {
        using var player = fixture.CreatePlayerClient();
        using var partner = fixture.CreatePlayerClient();
        await player.RegisterAsync();
        await partner.RegisterAsync();
        await player.PostAsJsonAsync(QueuePath, new { action = "join" }).StatusAsync(HttpStatusCode.OK);
        var offered = await (await partner.PostAsJsonAsync(QueuePath, new { action = "join" })).JsonAsync();
        Assert.Equal("ready", offered.GetProperty("status").GetString());
        await player.PostAsJsonAsync(DeletePath, Deletion()).StatusAsync(HttpStatusCode.NoContent);
        var status = await (await partner.GetAsync(QueuePath)).JsonAsync();
        Assert.Equal("waiting", status.GetProperty("status").GetString());
        await partner.PostAsJsonAsync(QueuePath, new { action = "leave" }).StatusAsync(HttpStatusCode.OK);
    }

    [SqlServerFact]
    public async Task A_failed_cleanup_rolls_back_identity_and_private_data()
    {
        using var factory = fixture.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services => services.AddScoped<IAccountDataDeletion>(_ => new FailingDeletion())));
        using var player = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://joelitaire.test") });
        player.DefaultRequestHeaders.Add("X-Joelitaire-Request", "1");
        TestClientAddressFilter.Assign(player);
        await player.RegisterAsync();
        var owner = await PlayerId(player);
        await player.PostAsJsonAsync(SoloPath, new { drawCount = 1 }).StatusAsync(HttpStatusCode.Created);
        await player.PostAsJsonAsync(DeletePath, Deletion()).StatusAsync(HttpStatusCode.InternalServerError);
        await player.GetAsync("/api/account/session").StatusAsync(HttpStatusCode.OK);
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM [SoloGames] WHERE [OwnerId] = @player", owner, Guid.Empty));
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM [AspNetUsers] WHERE [Id] = @player", owner, Guid.Empty));
    }

    private sealed class FailingDeletion : IAccountDataDeletion
    {
        public Task<IReadOnlyList<string>> DeleteAsync(DbTransaction transaction, string player, string replacement,
            DateTimeOffset now, CancellationToken cancellation) => throw new InvalidOperationException("Simulated cleanup failure");
    }

    private static async Task<string> PlayerId(HttpClient player) =>
        (await (await player.GetAsync("/api/account/session")).JsonAsync()).GetProperty("id").GetString()!;

    private static async Task<string> StartCoopAsync(HttpClient host, HttpClient guest, string mode)
    {
        var room = await (await host.PostAsync("/api/" + mode, null)).JsonAsync();
        var path = "/api/" + mode + "/" + room.GetProperty("id").GetGuid();
        await guest.PostAsync(path + "/join", null).StatusAsync(HttpStatusCode.OK);
        await ActionAsync(host, path, 1, "ready");
        await ActionAsync(guest, path, 2, "ready");
        await ActionAsync(host, path, 3, "start");
        return path;
    }

    private static Task ActionAsync(HttpClient client, string path, int version, string action) =>
        client.PostAsJsonAsync(path + "/actions", new { commandId = Guid.NewGuid(), expectedVersion = version, action })
            .StatusAsync(HttpStatusCode.OK);

    private static async Task<string> StartExhibitionAsync(HttpClient host, HttpClient guest)
    {
        var created = await (await host.PostAsJsonAsync("/api/race/rooms/", new { })).JsonAsync(HttpStatusCode.Created);
        var room = "/api/race/rooms/" + created.GetProperty("id").GetGuid();
        await guest.PostAsync(room + "/join", null).StatusAsync(HttpStatusCode.OK);
        await host.PutAsync(room + "/ready?ready=true", null).StatusAsync(HttpStatusCode.OK);
        await guest.PutAsync(room + "/ready?ready=true", null).StatusAsync(HttpStatusCode.OK);
        return room + "/match";
    }

    private static async Task WaitForBoardAsync(HttpClient client, string path)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (true)
        {
            var match = await (await client.GetAsync(path, timeout.Token)).JsonAsync();
            if (match.GetProperty("game").ValueKind == JsonValueKind.Object) return;
            await Task.Delay(100, timeout.Token);
        }
    }

    private static async Task<string> StartRankedAsync(HttpClient first, HttpClient second)
    {
        await first.PostAsJsonAsync(QueuePath, new { action = "join" }).StatusAsync(HttpStatusCode.OK);
        var offer = await (await second.PostAsJsonAsync(QueuePath, new { action = "join" })).JsonAsync();
        var offerId = offer.GetProperty("offerId").GetGuid();
        await first.PostAsJsonAsync(QueuePath, new { action = "accept", offerId }).StatusAsync(HttpStatusCode.OK);
        var match = await (await second.PostAsJsonAsync(QueuePath, new { action = "accept", offerId })).JsonAsync();
        return "/api/race/ranked/" + match.GetProperty("matchId").GetGuid() + "/match";
    }

    private async Task<int> CountAsync(string sql, string player, Guid game)
    {
        await using var connection = new SqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        Bind(command, sql, player, game);
        return (int)(await command.ExecuteScalarAsync())!;
    }

    private async Task SeedAsync(string sql, string player, Guid game)
    {
        await using var connection = new SqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        Bind(command, sql, player, game);
        await command.ExecuteNonQueryAsync();
    }

    private static void Bind(SqlCommand command, string sql, string player, Guid game)
    {
        command.CommandText = sql;
        command.Parameters.Add("@player", SqlDbType.NVarChar, 450).Value = player;
        command.Parameters.Add("@game", SqlDbType.UniqueIdentifier).Value = game;
    }
}
