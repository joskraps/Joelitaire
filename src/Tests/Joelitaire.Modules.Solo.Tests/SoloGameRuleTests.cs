using Joelitaire.Modules.Gameplay;
using Xunit;

namespace Joelitaire.Modules.Solo.Tests;

public sealed class SoloGameRuleTests
{
    [Fact]
    public void Expired_move_settles_the_run_without_drawing_and_ended_runs_reject_more_moves()
    {
        var now = DateTimeOffset.UnixEpoch;
        var board = new KlondikeBoard();
        board.Stock.Add(new(Suit.Hearts, 7));
        var game = SoloGame.Deal(board, 1, now.AddMinutes(1));
        Assert.Null(game.Execute(Command("undo"), now).View);
        var expired = game.Execute(Command("draw"), now.AddMinutes(1)).View;
        Assert.NotNull(expired);
        Assert.True(expired.TimedOut);
        Assert.Equal(1, expired.StockCount);
        Assert.Null(game.Execute(Command("draw"), now.AddMinutes(1)).View);
    }

    [Theory]
    [InlineData("draw")]
    [InlineData("move")]
    public void Idle_countdown_starts_on_first_legal_play_and_survives_undo(string action)
    {
        var now = DateTimeOffset.UnixEpoch.AddMinutes(20);
        var board = new KlondikeBoard();
        board.Stock.Add(new(Suit.Hearts, 7));
        board.Tableau[0].Add(new(Suit.Clubs, 1, true));
        var game = SoloGame.Deal(board, 1, deadline: null, timerMinutes: 3);

        Assert.False(game.Expire(now));
        Assert.Null(game.Execute(Command("undo"), now).View);
        Assert.Null(game.Read(now).Deadline);

        var play = action == "draw" ? Command(action)
            : new SoloCommand(Guid.NewGuid(), action, 0, new("tableau", 0), new("foundation", 0), 1);
        Assert.Equal(now.AddMinutes(3), game.Execute(play, now).View!.Deadline);
        Assert.Equal(now.AddMinutes(3), game.Execute(Command("undo"), now.AddSeconds(1)).View!.Deadline);
    }

    [Fact]
    public void Undo_keeps_exactly_one_hundred_moves_and_restores_each_previous_score()
    {
        var now = DateTimeOffset.UnixEpoch;
        var board = new KlondikeBoard();
        board.Stock.Add(new(Suit.Hearts, 7));
        var game = SoloGame.Deal(board, 1, null);
        for (var index = 0; index < 51; index++)
        {
            Assert.NotNull(game.Execute(Command("draw"), now).View);
            Assert.NotNull(game.Execute(Command("recycle"), now).View);
        }

        for (var index = 0; index < 100; index++)
            Assert.NotNull(game.Execute(Command("undo"), now).View);

        var remaining = game.Read(now);
        Assert.Equal(-20, remaining.Score);
        Assert.Equal(1, remaining.StockCount);
        Assert.False(remaining.CanUndo);
        Assert.Null(game.Execute(Command("undo"), now).View);
    }

    private static SoloCommand Command(string action) => new(Guid.NewGuid(), action, 0, null, null, null);
}
