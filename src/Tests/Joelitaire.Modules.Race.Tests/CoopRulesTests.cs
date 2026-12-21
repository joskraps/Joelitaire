using System.Text.Json;
using Joelitaire.Modules.Gameplay;
using Xunit;

namespace Joelitaire.Modules.Race.Tests;

public sealed class CoopRulesTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UnixEpoch;

    [Fact]
    public void Moves_expose_without_flipping_and_only_the_next_player_can_flip()
    {
        var room = Playing();
        var board = new KlondikeBoard();
        board.Tableau[0].Add(new(Suit.Clubs, 2));
        board.Tableau[0].Add(new(Suit.Hearts, 1, true));
        room.BoardState = JsonSerializer.Serialize(board.Snapshot());
        Assert.True(room.Apply("host", Command("move", new("tableau", 0), new("foundation", (int)Suit.Hearts)), Now));
        Assert.False(room.Board()!.Tableau[0][0].FaceUp);
        Assert.False(room.Apply("host", Command("flip", new("tableau", 0)), Now));
        Assert.True(room.Apply("guest", Command("flip", new("tableau", 0)), Now));
        Assert.True(room.Board()!.Tableau[0][0].FaceUp);
        Assert.True(room.HostTurn);
        Assert.False(room.Apply("host", Command("flip", new("tableau", 0)), Now));
    }

    [Fact]
    public void Disconnected_turn_passes_and_long_absence_abandons_without_loss()
    {
        var room = Playing();
        room.Contact(false, Now.AddSeconds(14));
        room.Advance(Now.AddSeconds(14));
        Assert.True(room.HostTurn);
        room.Advance(Now.AddSeconds(15));
        Assert.False(room.HostTurn);
        room.Contact(true, Now.AddSeconds(16));
        Assert.True(room.Apply("guest", Command("pass"), Now.AddSeconds(16)));
        Assert.True(room.HostTurn);
        room.Contact(true, Now.AddSeconds(60));
        room.Advance(Now.AddSeconds(89));
        Assert.Equal("abandoned", room.Status);
        Assert.Null(room.NextCheckAt);
    }

    [Fact]
    public void Mutual_concession_loses_and_leaving_lobby_does_not_record_game()
    {
        var room = Playing();
        Assert.True(room.Apply("guest", Command("concede"), Now));
        Assert.Equal("playing", room.Status);
        Assert.True(room.Apply("host", Command("concede"), Now));
        Assert.Equal("lost", room.Status);
        Assert.False(room.Apply("guest", Command("pass"), Now));

        var lobby = new CoopRoom { HostId = "host" };
        Assert.True(lobby.Apply("host", Command("leave"), Now));
        Assert.Equal("cancelled", lobby.Status);
        var active = Playing();
        Assert.True(active.Apply("host", Command("leave"), Now));
        Assert.Equal("abandoned", active.Status);
    }

    private static CoopRoom Playing()
    {
        var room = new CoopRoom { HostId = "host", GuestId = "guest", HostReady = true, GuestReady = true };
        Assert.True(room.Apply("host", Command("start"), Now));
        return room;
    }

    private static CoopCommand Command(string action, PileAddress? from = null, PileAddress? to = null) =>
        new(Guid.NewGuid(), 0, action, from, to, 1);
}
