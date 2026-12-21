using System.Text.Json;
using Joelitaire.Modules.Gameplay;
using Xunit;

namespace Joelitaire.Modules.Race.Tests;

public sealed class CompetitionRulesTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UnixEpoch;

    [Fact]
    public void Players_score_their_own_actions_and_repeated_card_placements_do_not_earn_points()
    {
        var room = Start();
        var board = new KlondikeBoard();
        board.Tableau[0].Add(new(Suit.Clubs, 2));
        board.Tableau[0].Add(new(Suit.Hearts, 1, true));
        room.BoardState = JsonSerializer.Serialize(board.Snapshot());
        var tableau = new PileAddress("tableau", 0);
        var foundation = new PileAddress("foundation", (int)Suit.Hearts);
        Assert.True(room.Apply("host", Command("move", tableau, foundation), Now));
        Assert.Equal(10, room.HostScore);
        Assert.True(room.Apply("guest", Command("flip", tableau), Now));
        Assert.Equal(5, room.GuestScore);
        Assert.True(room.Apply("host", Command("move", foundation, tableau), Now));
        Assert.Equal(0, room.HostScore);
        Assert.True(room.Apply("guest", Command("move", tableau, foundation), Now));
        Assert.Equal(5, room.GuestScore);
        Assert.True(room.Apply("host", Command("pass"), Now));
        Assert.True(room.Apply("guest", Command("pass"), Now));
        Assert.Equal("guest", room.Winner);
        Assert.Equal("passes", room.DecidedBy);
    }

    [Fact]
    public void Finishing_the_board_rewards_both_players_and_preserves_the_score_winner()
    {
        var room = Start();
        var board = new KlondikeBoard();
        foreach (var suit in Enum.GetValues<Suit>())
            board.Foundations[(int)suit].AddRange(Enumerable.Range(1, suit == Suit.Clubs ? 12 : 13).Select(rank => new Card(suit, rank, true)));
        board.Waste.Add(new(Suit.Clubs, 13, true));
        room.BoardState = JsonSerializer.Serialize(board.Snapshot());
        room.GuestScore = 15;
        Assert.True(room.Apply("host", Command("move", new("waste", null), new("foundation", (int)Suit.Clubs)), Now));
        Assert.Equal("guest", room.Winner);
        Assert.Equal("completed", room.DecidedBy);
        Assert.Equal(2010, room.Score(true));
        Assert.Equal(2015, room.Score(false));
        Assert.False(room.Apply("host", Command("pass"), Now));
    }

    [Fact]
    public void Equal_points_draw_and_forfeit_is_distinct_from_played_win()
    {
        var room = Start();
        Assert.True(room.Apply("host", Command("pass"), Now));
        Assert.True(room.Apply("guest", Command("pass"), Now));
        Assert.Equal("draw", room.Winner);
        var forfeited = Start();
        Assert.True(forfeited.Apply("guest", Command("concede"), Now));
        Assert.Equal("host", forfeited.Winner);
        Assert.Equal("forfeit", forfeited.DecidedBy);
        var expired = Start();
        expired.Contact(false, Now.AddSeconds(74));
        expired.Advance(Now.AddSeconds(75));
        Assert.Equal("guest", expired.Winner);
        var gone = Start();
        gone.Advance(Now.AddSeconds(75));
        Assert.Equal("abandoned", gone.Status);
        Assert.Null(gone.Winner);
    }

    [Fact]
    public void Waste_placements_score_once_and_two_unproductive_recycles_settle()
    {
        var room = Start();
        var board = new KlondikeBoard();
        board.Waste.Add(new(Suit.Hearts, 1, true));
        board.Tableau[0].Add(new(Suit.Clubs, 2, true));
        room.BoardState = JsonSerializer.Serialize(board.Snapshot());
        Assert.True(room.Apply("host", Command("move", new("waste", null), new("tableau", 0)), Now));
        Assert.Equal(5, room.HostScore);
        var stalled = Start();
        board = new KlondikeBoard();
        board.Waste.Add(new(Suit.Hearts, 1, true));
        stalled.BoardState = JsonSerializer.Serialize(board.Snapshot());
        Assert.True(stalled.Apply("host", Command("recycle"), Now));
        Assert.True(stalled.Apply("guest", Command("draw"), Now));
        Assert.True(stalled.Apply("host", Command("recycle"), Now));
        Assert.Equal("stalled", stalled.DecidedBy);
        Assert.Equal(-40, stalled.HostScore);
        Assert.Equal("guest", stalled.Winner);
    }

    private static CoopRoom Start()
    {
        var room = new CoopRoom { HostId = "host", GuestId = "guest", HostReady = true, GuestReady = true, Competitive = true };
        Assert.True(room.Apply("host", Command("start"), Now));
        return room;
    }

    private static CoopCommand Command(string action, PileAddress? from = null, PileAddress? to = null) =>
        new(Guid.NewGuid(), 0, action, from, to, 1);
}
