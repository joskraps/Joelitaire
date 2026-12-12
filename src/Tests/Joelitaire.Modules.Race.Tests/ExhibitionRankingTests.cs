using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using System.Security.Claims;
using System.Text.Json;
using Joelitaire.Foundations.Shared;
using Joelitaire.Modules.Gameplay;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Joelitaire.Foundations.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Joelitaire.Modules.Race.Tests;

public sealed class ExhibitionRankingTests
{
    private static readonly DateTimeOffset Start = DateTimeOffset.UnixEpoch.AddYears(56);

    [SqlServerTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Fastest_times_are_account_scoped_and_limited_per_configuration(bool human)
    {
        var connection = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("JOELITAIRE_RACE_TEST_SQL"))
        {
            InitialCatalog = $"JoelitaireRankingTest_{Guid.NewGuid():N}",
        };
        var configuration = new ConfigurationManager { ["ConnectionStrings:joelitaire"] = connection.ConnectionString };
        var builder = new DbContextOptionsBuilder<RaceDb>();
        builder.UseJoelitaireSql(configuration, "__RaceMigrationsHistory");
        var options = builder.Options;
        await using var db = new RaceDb(options);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        var ct = timeout.Token;

        try
        {
            await db.Database.MigrateAsync(ct);
            for (var i = 12; i >= 1; i--)
                Seed(db, human, "player", 1, null, false, BotDifficulty.Quick, 1000 + i);
            Seed(db, human, "player", 3, null, false, BotDifficulty.Quick, 1101);
            Seed(db, human, "player", 1, 1, false, BotDifficulty.Quick, 1102);
            Seed(db, human, "player", 1, 2, false, BotDifficulty.Quick, 1103);
            Seed(db, human, "player", 1, null, true, BotDifficulty.Quick, 1104);
            if (!human)
                Seed(db, human, "player", 1, null, false, BotDifficulty.Relaxed, 1105);
            Seed(db, human, "other", 1, null, false, BotDifficulty.Quick, 500);
            await db.SaveChangesAsync(ct);
            var beforeCutover = (await db.Database.GetAppliedMigrationsAsync(ct)).Single(id => id.EndsWith("_AddRaceCommandReceipts", StringComparison.Ordinal));
            await db.GetService<IMigrator>().MigrateAsync(beforeCutover, ct);
            await db.Database.MigrateAsync(ct);
            db.ChangeTracker.Clear();

            if (human)
            {
                var room = await db.Rooms.FirstAsync(ct);
                Assert.Null(room.RestoreMatch().Host.Score);
                Assert.Null(room.RestoreMatch().Guest.Score);
                Assert.Equal("host", room.RestoreMatch().Winner);
            }
            else
            {
                var bot = await db.BotMatches.FirstAsync(ct);
                Assert.Null(bot.PlayerScore);
                Assert.Null(bot.BotScore);
                Assert.Null(bot.Restore().Player.Score);
                Assert.Equal("player", bot.Winner);
            }

            var identity = new ClaimsPrincipal(new ClaimsIdentity([new Claim(PlayerClaims.Subject, "player")], "test"));
            var response = human
                ? await PlayerResultsEndpoints.ReadFastestAsync(identity, db, ct)
                : await BotResultsEndpoints.ReadFastestAsync(identity, db, ct);
            using var json = JsonDocument.Parse(JsonSerializer.Serialize(Assert.IsAssignableFrom<IValueHttpResult>(response).Value));
            var groups = json.RootElement.EnumerateArray().ToArray();
            Assert.Equal(human ? 5 : 6, groups.Length);
            var mainGroup = Assert.Single(groups, group => group.GetProperty("times").GetArrayLength() == 10);
            Assert.Equal(Enumerable.Range(1001, 10),
                mainGroup.GetProperty("times").EnumerateArray().Select(time => time.GetProperty("PlayerMilliseconds").GetInt32()));
            Assert.Equal(Enumerable.Range(1101, human ? 4 : 5), groups
                .Where(group => group.GetProperty("times").GetArrayLength() == 1)
                .Select(group => group.GetProperty("times")[0].GetProperty("PlayerMilliseconds").GetInt32()).Order());
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    private static void Seed(RaceDb db, bool human, string player, int drawCount, int? minutes, bool verified,
        BotDifficulty difficulty, int elapsed)
    {
        var board = new KlondikeBoard();
        var at = Start.AddMilliseconds(elapsed);
        if (human)
        {
            var room = new RaceRoom
            {
                HostId = player, GuestId = "opponent", DrawCount = drawCount,
                CountdownMinutes = minutes, GuaranteedSolvable = verified,
            };
            room.Begin(Start.AddSeconds(-3));
            var match = new PlayerRaceMatch(new(board, drawCount), new(board.Copy(), drawCount), null, null);
            match.Host.End("completed", at);
            match.Resolve(at);
            room.SaveMatch(match, at);
            db.Rooms.Add(room);
            return;
        }

        var record = new BotMatchRecord
        {
            OwnerId = player, StartsAt = Start, DrawCount = drawCount, CountdownMinutes = minutes,
            GuaranteedSolvable = verified, Difficulty = difficulty,
        };
        var bot = new BotExhibitionMatch(board, drawCount, minutes, difficulty, Start);
        bot.Player.End("completed", at);
        bot.Bot.End("opponentCompleted", at);
        bot = BotExhibitionMatch.Restore(bot.Snapshot() with { Winner = "player", DecidedBy = "completion" },
            drawCount, minutes, difficulty, Start);
        record.Save(bot, BotMatchView.Read(record.Id, drawCount, bot, at));
        db.BotMatches.Add(record);
    }
}
