using System.Security.Cryptography;

namespace Joelitaire.Modules.Gameplay;

public sealed class KlondikeBoard
{
    public List<Card> Stock { get; private init; } = [];
    public List<Card> Waste { get; private init; } = [];
    public List<Card>[] Tableau { get; private init; } = CreatePiles(7);
    public List<Card>[] Foundations { get; private init; } = CreatePiles(4);

    public bool IsWon => Foundations.All(pile => pile.Count == 13);

    public static KlondikeBoard Deal()
    {
        var deck = (from suit in Enum.GetValues<Suit>()
                    from rank in Enumerable.Range(1, 13)
                    select new Card(suit, rank)).ToArray();
        RandomNumberGenerator.Shuffle(deck.AsSpan());

        var board = new KlondikeBoard();
        var next = 0;
        for (var row = 0; row < 7; row++)
        {
            for (var column = row; column < 7; column++)
            {
                board.Tableau[column].Add(deck[next++] with { FaceUp = row == column });
            }
        }

        board.Stock.AddRange(deck[next..]);
        return board;
    }

    public BoardSnapshot Snapshot() => new(Stock, Waste, Tableau, Foundations);

    public static KlondikeBoard Restore(BoardSnapshot state) => new()
    {
        Stock = state.Stock,
        Waste = state.Waste,
        Tableau = state.Tableau,
        Foundations = state.Foundations
    };

    public KlondikeBoard Copy() => new()
    {
        Stock = [.. Stock],
        Waste = [.. Waste],
        Tableau = Tableau.Select(pile => new List<Card>(pile)).ToArray(),
        Foundations = Foundations.Select(pile => new List<Card>(pile)).ToArray()
    };

    public bool Draw(int count = 1)
    {
        var drawn = Math.Min(count, Stock.Count);
        for (var index = 0; index < drawn; index++)
        {
            Waste.Add(Stock[^1] with { FaceUp = true });
            Stock.RemoveAt(Stock.Count - 1);
        }
        return drawn > 0;
    }

    public bool Recycle()
    {
        if (Stock.Count != 0 || Waste.Count == 0)
            return false;

        for (var index = Waste.Count - 1; index >= 0; index--)
            Stock.Add(Waste[index] with { FaceUp = false });

        Waste.Clear();
        return true;
    }

    public bool Flip(PileAddress? address)
    {
        if (address is not { Pile: "tableau", Index: >= 0 and < 7 }) return false;
        var pile = Tableau[address.Index!.Value];
        if (pile.Count == 0 || pile[^1].FaceUp) return false;
        pile[^1] = pile[^1] with { FaceUp = true };
        return true;
    }

    public bool CanMove(PileAddress? from, PileAddress? to, int count)
    {
        var source = FindPile(from?.Pile, from?.Index);
        var target = FindPile(to?.Pile, to?.Index);
        return from is not null && to is not null && source is not null && target is not null &&
            IsLegalMove(from, to, count, source, target);
    }

    public bool Move(PileAddress? from, PileAddress? to, int count, bool revealExposedCard)
    {
        var source = FindPile(from?.Pile, from?.Index);
        var target = FindPile(to?.Pile, to?.Index);
        if (from is null || to is null || source is null || target is null ||
            !IsLegalMove(from, to, count, source, target))
            return false;

        var start = source.Count - count;
        target.AddRange(source.GetRange(start, count));
        source.RemoveRange(start, count);
        if (revealExposedCard && from.Pile == "tableau" && source.Count > 0 && !source[^1].FaceUp)
            source[^1] = source[^1] with { FaceUp = true };
        return true;
    }

    private static bool IsLegalMove(PileAddress from, PileAddress to, int count, List<Card> source, List<Card> target)
    {
        if (to.Pile is not ("tableau" or "foundation") || source == target ||
            count < 1 || count > source.Count || (from.Pile != "tableau" && count != 1))
            return false;

        var start = source.Count - count;
        var first = source[start];
        if (!first.FaceUp)
            return false;

        for (var index = start + 1; index < source.Count; index++)
        {
            if (!FollowsInTableau(source[index - 1], source[index]))
                return false;
        }

        return to.Pile == "foundation"
            ? count == 1 && to.Index == (int)first.Suit && first.Rank == target.Count + 1
            : target.Count == 0 ? first.Rank == 13 : FollowsInTableau(target[^1], first);
    }

    public KlondikeBoard? FinishAvailableCards()
    {
        if (Stock.Count != 0 || Waste.Count != 0 || Tableau.Any(pile => pile.Any(card => !card.FaceUp)))
            return null;

        var finished = Copy();
        while (!finished.IsWon)
        {
            var moved = false;
            for (var column = 0; column < finished.Tableau.Length; column++)
                moved |= finished.MoveTopToFoundation(new("tableau", column), finished.Tableau[column]);

            if (!moved)
                return null;
        }

        return finished;
    }

    private bool MoveTopToFoundation(PileAddress source, List<Card> pile) =>
        pile.Count > 0 && Move(source, new("foundation", (int)pile[^1].Suit), 1, revealExposedCard: false);

    private static bool FollowsInTableau(Card below, Card above) =>
        below.FaceUp && above.FaceUp && below.IsRed != above.IsRed && below.Rank == above.Rank + 1;

    private List<Card>? FindPile(string? pile, int? index) => pile switch
    {
        "tableau" when index is >= 0 and < 7 => Tableau[index.Value],
        "foundation" when index is >= 0 and < 4 => Foundations[index.Value],
        "waste" when index is null => Waste,
        _ => null
    };

    private static List<Card>[] CreatePiles(int count) =>
        Enumerable.Range(0, count).Select(_ => new List<Card>()).ToArray();
}
