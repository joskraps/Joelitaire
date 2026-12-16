using Joelitaire.Modules.Gameplay;
using Xunit;

namespace Joelitaire.Modules.Race.Tests;

public sealed class BotTimingTests
{
    private static readonly DateTimeOffset Start = DateTimeOffset.UnixEpoch.AddHours(1);

    [Fact]
    public void Bot_ticks_on_its_due_time_and_timeout_freezes_both_scores()
    {
        var deal = new KlondikeBoard();
        deal.Stock.Add(new(Suit.Clubs, 7));
        var match = new BotExhibitionMatch(deal, 1, 1, BotDifficulty.Quick, Start);
        Assert.False(match.ApplyPlayerAction(new("draw"), 0, Start.AddSeconds(-1)));
        Assert.Equal(0, match.Bot.Version);
        Assert.True(match.ApplyPlayerAction(new("draw"), 0, Start.AddSeconds(2)));
        Assert.Equal(0, match.Bot.Version);
        match.Tick(Start.AddSeconds(2));
        Assert.Equal(1, match.Bot.Version);
        Assert.Single(match.Bot.Board.Waste);
        match.Tick(Start.AddMinutes(1));
        Assert.Equal("timedOut", match.Player.Status);
        Assert.Equal("conceded", match.Bot.Status);
        Assert.Equal("draw", match.Winner);
        Assert.Equal("points", match.DecidedBy);
        Assert.Null(match.NextBotActionAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(1)]
    public void Clock_and_bot_wait_for_first_accepted_player_action(int? minutes)
    {
        var deal = new KlondikeBoard();
        deal.Stock.Add(new(Suit.Clubs, 7));
        var match = new BotExhibitionMatch(deal, 1, minutes, BotDifficulty.Quick, Start, clockStartsOnPlay: true);
        var first = Start.AddMinutes(5);
        match.Tick(first);
        Assert.False(match.ApplyPlayerAction(new("undo"), 0, first));
        Assert.Null(match.Deadline);
        Assert.Null(match.NextBotActionAt);
        Assert.Equal(0, match.Bot.Version);

        Assert.True(match.ApplyPlayerAction(new("draw"), 0, first));
        var saved = BotExhibitionMatch.Restore(match.Snapshot(), 1, minutes, BotDifficulty.Quick, Start);
        Assert.Equal(first, saved.ClockStartedAt);
        Assert.Equal(minutes is { } duration ? first.AddMinutes(duration) : (DateTimeOffset?)null, saved.Deadline);
        Assert.Equal(first.AddSeconds(2), saved.NextBotActionAt);
        saved.Tick(first.AddSeconds(2));
        Assert.Equal(1, saved.Bot.Version);
    }

    [Fact]
    public void Conceding_before_a_move_settles_without_starting_the_clock_or_the_bot()
    {
        var match = new BotExhibitionMatch(new KlondikeBoard(), 1, 1, BotDifficulty.Quick, Start,
            clockStartsOnPlay: true);

        Assert.True(match.ApplyPlayerAction(new("concede"), 0, Start.AddMinutes(2)));

        Assert.Null(match.ClockStartedAt);
        Assert.Null(match.Deadline);
        Assert.Null(match.NextBotActionAt);
        Assert.Equal("draw", match.Winner);
        Assert.Equal("points", match.DecidedBy);
    }

    [Theory]
    [InlineData(true, "player")]
    [InlineData(false, "bot")]
    public void Completion_on_either_board_ends_the_other_run(bool playerMovesFirst, string winner)
    {
        var board = new KlondikeBoard();
        foreach (var suit in Enum.GetValues<Suit>())
            board.Foundations[(int)suit].AddRange(Enumerable.Range(1, suit == Suit.Clubs ? 12 : 13)
                .Select(rank => new Card(suit, rank, true)));
        board.Tableau[0].Add(new(Suit.Clubs, 13, true));
        var match = new BotExhibitionMatch(board, 1, null, BotDifficulty.Quick, Start);

        if (playerMovesFirst)
        {
            Assert.True(match.ApplyPlayerAction(new("move", new("tableau", 0), new("foundation", (int)Suit.Clubs)),
                0, Start.AddSeconds(2)));
        }
        else
        {
            match.Tick(Start.AddSeconds(2));
        }

        Assert.Equal(winner, match.Winner);
        Assert.Equal("completion", match.DecidedBy);
        Assert.Equal("opponentCompleted", playerMovesFirst ? match.Bot.Status : match.Player.Status);
    }
}
