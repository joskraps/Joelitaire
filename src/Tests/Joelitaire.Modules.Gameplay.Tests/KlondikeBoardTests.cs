using Xunit;

namespace Joelitaire.Modules.Gameplay.Tests;

public sealed class KlondikeBoardTests
{
    [Fact]
    public void Deal_contains_every_card_once_and_only_tableau_tops_are_revealed()
    {
        var board = KlondikeBoard.Deal();
        Assert.Equal(24, board.Stock.Count);
        Assert.Empty(board.Waste);
        Assert.All(board.Stock, card => Assert.False(card.FaceUp));
        Assert.All(board.Foundations, Assert.Empty);
        Assert.Equal(Enumerable.Range(1, 7), board.Tableau.Select(pile => pile.Count));
        Assert.All(board.Tableau, pile =>
        {
            Assert.True(pile[^1].FaceUp);
            Assert.All(pile.Take(pile.Count - 1), card => Assert.False(card.FaceUp));
        });
        Assert.Equal(52, board.Stock.Concat(board.Tableau.SelectMany(pile => pile))
            .Select(card => (card.Suit, card.Rank)).Distinct().Count());
    }

    [Fact]
    public void Draw_three_with_short_stock_and_recycle_preserves_card_order()
    {
        var board = new KlondikeBoard();
        board.Stock.AddRange([new(Suit.Clubs, 1), new(Suit.Diamonds, 2)]);
        Assert.False(board.Recycle());
        Assert.True(board.Draw(3));
        Assert.Equal(new[] { 2, 1 }, board.Waste.Select(card => card.Rank));
        Assert.All(board.Waste, card => Assert.True(card.FaceUp));
        Assert.False(board.Draw());
        Assert.True(board.Recycle());
        Assert.False(board.Recycle());
        Assert.Equal(new[] { 1, 2 }, board.Stock.Select(card => card.Rank));
        Assert.All(board.Stock, card => Assert.False(card.FaceUp));
        Assert.True(board.Draw());
        Assert.Equal(2, Assert.Single(board.Waste).Rank);
    }

    [Fact]
    public void Moving_an_alternating_stack_reveals_only_the_source_top()
    {
        var board = new KlondikeBoard();
        board.Tableau[0].AddRange([new(Suit.Clubs, 4), new(Suit.Spades, 12, true), new(Suit.Hearts, 11, true)]);
        board.Tableau[1].Add(new(Suit.Diamonds, 13, true));

        Assert.False(board.CanMove(new("tableau", 0), new("tableau", 1), 3));
        Assert.False(board.CanMove(new("tableau", 0), new("tableau", 0), 2));
        Assert.False(board.CanMove(new("tableau", 0), new("tableau", 7), 2));
        Assert.False(board.CanMove(new("tableau", 0), new("tableau", 1), 0));
        Assert.False(board.Move(null, new("tableau", 1), 1, true));
        Assert.False(board.Move(new("tableau", 0), null, 1, true));
        Assert.True(board.CanMove(new("tableau", 0), new("tableau", 1), 2));
        var move = ScoredPlay.Apply(board, "move", new("tableau", 0), new("tableau", 1), 2, 1);
        Assert.NotNull(move);
        Assert.Equal(5, move.Points);
        Assert.Equal(new[] { 13, 12, 11 }, move.Board.Tableau[1].Select(card => card.Rank));
        Assert.True(Assert.Single(move.Board.Tableau[0]).FaceUp);
        Assert.False(board.Tableau[0][0].FaceUp);
    }

    [Fact]
    public void Foundations_require_the_next_rank_and_suit_and_empty_tableau_requires_a_king()
    {
        var board = new KlondikeBoard();
        board.Waste.Add(new(Suit.Hearts, 1, true));
        Assert.False(board.Move(new("waste", null), new("tableau", 0), 1, true));
        Assert.False(board.Move(new("waste", null), new("foundation", (int)Suit.Clubs), 1, true));
        Assert.True(board.Move(new("waste", null), new("foundation", (int)Suit.Hearts), 1, true));
        board.Waste.Add(new(Suit.Hearts, 3, true));
        Assert.False(board.Move(new("waste", null), new("foundation", (int)Suit.Hearts), 1, true));
        board.Waste.Add(new(Suit.Clubs, 13, true));
        Assert.False(board.Move(new("waste", null), new("tableau", 0), 2, true));
        Assert.True(board.Move(new("waste", null), new("tableau", 0), 1, true));
        Assert.False(board.Move(new("tableau", 0), new("waste", null), 1, true));
        Assert.Null(ScoredPlay.Apply(board, "unsupported", null, null, 1, 1));
    }

    [Fact]
    public void Auto_finish_requires_empty_stock_and_waste_and_does_not_mutate_the_input()
    {
        var board = new KlondikeBoard();
        foreach (var suit in Enum.GetValues<Suit>())
            board.Foundations[(int)suit].AddRange(Enumerable.Range(1, 13).Select(rank => new Card(suit, rank, true)));
        var king = board.Foundations[(int)Suit.Clubs][^1];
        board.Foundations[(int)Suit.Clubs].RemoveAt(12);
        board.Tableau[0].Add(king);
        board.Stock.Add(new(Suit.Hearts, 1));
        Assert.Null(board.FinishAvailableCards());
        Assert.True(board.Draw());
        Assert.Null(board.FinishAvailableCards());
        board.Waste.Clear();
        Assert.NotNull(board.FinishAvailableCards());
        Assert.True(board.FinishAvailableCards()!.IsWon);
        Assert.False(board.IsWon);
        board.Tableau[0][0] = king with { FaceUp = false };
        Assert.Null(board.FinishAvailableCards());
        Assert.Null(new KlondikeBoard().FinishAvailableCards());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void Verified_deals_restore_as_independent_playable_boards(int drawCount)
    {
        var first = VerifiedDeals.Choose(drawCount);
        Assert.True(first.Draw(drawCount));
        var second = VerifiedDeals.Choose(drawCount);
        Assert.Equal(24, second.Stock.Count);
        Assert.Empty(second.Waste);
    }
}
