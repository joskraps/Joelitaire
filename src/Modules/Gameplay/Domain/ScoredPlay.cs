namespace Joelitaire.Modules.Gameplay;

public sealed record ScoredPlay(KlondikeBoard Board, long Points)
{
    public static ScoredPlay? Apply(KlondikeBoard board, string action, PileAddress? from, PileAddress? to,
        int count, int drawCount)
    {
        var next = board.Copy();
        var applied = action switch
        {
            "draw" => next.Draw(drawCount),
            "recycle" => next.Recycle(),
            "move" => next.Move(from, to, count, revealExposedCard: true),
            _ => false
        };
        if (!applied)
            return null;

        var cleared = next.IsWon ? next : next.FinishAvailableCards() ?? next;
        var foundationDelta = cleared.Foundations.Sum(pile => pile.Count) - board.Foundations.Sum(pile => pile.Count);
        var revealed = HiddenCount(board) - HiddenCount(next);
        return new(cleared, GameScoring.CardPlay(foundationDelta, revealed,
            action == "move" && from?.Pile == "waste" && to?.Pile == "tableau", action == "recycle"));
    }

    private static int HiddenCount(KlondikeBoard board) =>
        board.Tableau.Sum(pile => pile.Count(card => !card.FaceUp));
}
