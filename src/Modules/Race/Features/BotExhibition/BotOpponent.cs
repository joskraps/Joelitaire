using Joelitaire.Modules.Gameplay;

namespace Joelitaire.Modules.Race;

public static class BotOpponent
{
    public static BotAction ChooseAction(KlondikeBoard board, bool playedCardSinceRecycle)
    {
        var visible = KlondikeBoard.Restore(new BoardSnapshot(
            [],
            board.Waste.Count == 0 ? [] : [board.Waste[^1]],
            board.Tableau.Select(pile => pile.Select(card => card.FaceUp ? card : default).ToList()).ToArray(),
            board.Foundations.Select(pile => new List<Card>(pile)).ToArray()));

        for (var column = 0; column < visible.Tableau.Length; column++)
        {
            var pile = visible.Tableau[column];
            var count = pile.AsEnumerable().Reverse().TakeWhile(card => card.FaceUp).Count();
            if (count == 0 || count == pile.Count)
                continue;

            var from = new PileAddress("tableau", column);
            if (count == 1 && MoveToFoundation(visible, from, pile[^1]) is { } foundationMove)
                return foundationMove;
            if (MoveToTableau(visible, from, count) is { } tableauMove)
                return tableauMove;
        }

        var waste = new PileAddress("waste", null);
        if (visible.Waste.Count > 0 && MoveToFoundation(visible, waste, visible.Waste[^1]) is { } wasteFoundation)
            return wasteFoundation;

        for (var column = 0; column < visible.Tableau.Length; column++)
        {
            var pile = visible.Tableau[column];
            if (pile.Count > 0 && MoveToFoundation(visible, new("tableau", column), pile[^1]) is { } foundation)
                return foundation;
        }

        if (visible.Waste.Count > 0 && MoveToTableau(visible, waste, 1) is { } wasteTableau)
            return wasteTableau;

        if (board.Stock.Count > 0)
            return new("draw");
        return new(board.Waste.Count > 0 && playedCardSinceRecycle ? "recycle" : "concede");
    }

    private static BotAction? MoveToFoundation(KlondikeBoard board, PileAddress from, Card card)
    {
        var to = new PileAddress("foundation", (int)card.Suit);
        return board.CanMove(from, to, 1) ? new("move", from, to) : null;
    }

    private static BotAction? MoveToTableau(KlondikeBoard board, PileAddress from, int count)
    {
        for (var column = 0; column < board.Tableau.Length; column++)
        {
            var to = new PileAddress("tableau", column);
            if (board.CanMove(from, to, count))
                return new("move", from, to, count);
        }

        return null;
    }
}
