using Joelitaire.Modules.Gameplay;
using Xunit;

namespace Joelitaire.Modules.Race.Tests;

public sealed class BotOpponentTests
{
    [Fact]
    public void Opponent_reveals_a_hidden_card_before_using_an_available_waste_ace()
    {
        var board = new KlondikeBoard();
        board.Tableau[0].AddRange([new(Suit.Hearts, 4), new(Suit.Clubs, 1, true)]);
        board.Waste.Add(new(Suit.Spades, 1, true));

        var action = BotOpponent.ChooseAction(board, false);
        Assert.Equal(new PileAddress("tableau", 0), action.From);
        Assert.Equal(new PileAddress("foundation", (int)Suit.Clubs), action.To);
        Assert.True(board.CanMove(action.From, action.To, action.Count));
    }

    [Fact]
    public void Opponent_moves_a_stack_to_reveal_a_card_even_when_an_ace_is_available()
    {
        var board = new KlondikeBoard();
        board.Tableau[0].AddRange([new(Suit.Clubs, 2), new(Suit.Hearts, 8, true), new(Suit.Spades, 7, true)]);
        board.Tableau[1].Add(new(Suit.Clubs, 9, true));
        board.Waste.Add(new(Suit.Hearts, 1, true));

        var action = BotOpponent.ChooseAction(board, false);
        Assert.Equal(new PileAddress("tableau", 0), action.From);
        Assert.Equal(new PileAddress("tableau", 1), action.To);
        Assert.Equal(2, action.Count);
    }

    [Fact]
    public void Opponent_uses_only_the_top_waste_card()
    {
        var board = new KlondikeBoard();
        board.Waste.AddRange([new(Suit.Clubs, 1, true), new(Suit.Hearts, 13, true)]);
        var action = BotOpponent.ChooseAction(board, false);
        Assert.Equal(new PileAddress("waste", null), action.From);
        Assert.Equal(new PileAddress("tableau", 0), action.To);
        board.Waste.RemoveAt(1);
        Assert.Equal(new PileAddress("foundation", (int)Suit.Clubs), BotOpponent.ChooseAction(board, false).To);
    }

    [Fact]
    public void Opponent_draws_recycles_or_concedes_based_on_stock_and_progress()
    {
        var board = new KlondikeBoard();
        board.Stock.Add(new(Suit.Clubs, 4));
        Assert.Equal("draw", BotOpponent.ChooseAction(board, false).Action);
        board.Draw();
        Assert.Equal("recycle", BotOpponent.ChooseAction(board, true).Action);
        Assert.Equal("concede", BotOpponent.ChooseAction(board, false).Action);
        board.Waste.Clear();
        Assert.Equal("concede", BotOpponent.ChooseAction(board, true).Action);
        board.Tableau[2].Add(new(Suit.Spades, 1, true));
        Assert.Equal(new PileAddress("foundation", (int)Suit.Spades), BotOpponent.ChooseAction(board, false).To);
    }
}
