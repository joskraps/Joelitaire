using Joelitaire.Modules.Gameplay;
using Xunit;

namespace Joelitaire.Modules.Solo.Tests;

public sealed class SoloChallengeTests
{
    [Fact]
    public void Rotation_offers_all_five_goals_and_verifies_twelve_one_pass_deals()
    {
        var challenges = Enumerable.Range(0, 5).Select(SoloChallenge.ForDay).ToArray();
        Assert.Equal(5, challenges.Select(challenge => challenge.Kind).Distinct().Count());
        var onePass = Assert.Single(challenges, challenge => !challenge.AllowRecycle);
        for (var dealIndex = 0; dealIndex < 12; dealIndex++)
        {
            var board = onePass.Deal(dealIndex * 5);
            Assert.Equal(24, board.Stock.Count);
            Assert.Equal(52, board.Stock.Concat(board.Tableau.SelectMany(pile => pile)).DistinctBy(card => (card.Suit, card.Rank)).Count());
            Assert.Empty(board.Waste);
        }
    }

    [Fact]
    public void Stock_can_be_recycled_in_a_standard_game_but_not_one_pass()
    {
        var board = new KlondikeBoard();
        board.Waste.Add(new(Suit.Clubs, 1, true));
        var challenge = SoloChallenge.ForKind(ChallengeKind.OnePass);
        var game = SoloGame.Deal(board, 1, null, challenge: challenge);
        var command = new SoloCommand(Guid.NewGuid(), "recycle", 0, null, null, null);
        Assert.Null(game.Execute(command, DateTimeOffset.UtcNow).View);
        Assert.Equal(1, game.Read(DateTimeOffset.UtcNow).WasteCount);
        var standard = SoloGame.Deal(board, 1, null);
        Assert.Equal(1, standard.Execute(command, DateTimeOffset.UtcNow).View?.StockCount);
    }

    [Fact]
    public void Tableau_and_balanced_goals_measure_current_board_progress()
    {
        var tableau = SoloChallenge.ForKind(ChallengeKind.TableauExplorer);
        var board = tableau.Deal(0);
        Assert.Equal(0, tableau.Count(board));
        foreach (var pile in board.Tableau)
            for (var index = 0; index < pile.Count; index++)
                pile[index] = pile[index] with { FaceUp = true };
        Assert.Equal(21, tableau.Count(board));

        var balanced = SoloChallenge.ForKind(ChallengeKind.BalancedFoundations);
        foreach (var suit in Enum.GetValues<Suit>())
        {
            board.Foundations[(int)suit].AddRange(Enumerable.Range(1, 5).Select(rank => new Card(suit, rank, true)));
            Assert.Equal((int)suit + 1, balanced.Count(board));
        }
    }
}
