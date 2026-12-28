using System.Security.Cryptography;
using System.Text.Json;


namespace Joelitaire.Modules.Gameplay;

public static class VerifiedDeals
{
    private static readonly Lazy<ILookup<int, VerifiedDeal>> Verified = new(Load);

    public static KlondikeBoard Choose(int drawCount)
    {
        var deals = Verified.Value[drawCount].ToArray();
        return KlondikeBoard.Restore(deals[RandomNumberGenerator.GetInt32(deals.Length)].Board).Copy();
    }

    public static KlondikeBoard ChooseChallenge(int drawCount, int seed, bool onePass)
    {
        var deals = Verified.Value[drawCount].ToArray();
        var deal = deals[seed % deals.Length];
        return onePass ? ArrangeOnePass(deal) : KlondikeBoard.Restore(deal.Board).Copy();
    }

    public static BoardSnapshot[] ChooseDistinct(int drawCount, int count)
    {
        var deals = Verified.Value[drawCount].ToArray();
        if (count > deals.Length)
            throw new InvalidOperationException("The verified deal pool is too small for the requested schedule.");

        for (var index = 0; index < count; index++)
        {
            var picked = RandomNumberGenerator.GetInt32(index, deals.Length);
            (deals[index], deals[picked]) = (deals[picked], deals[index]);
        }
        return deals.Take(count).Select(deal => KlondikeBoard.Restore(deal.Board).Copy().Snapshot()).ToArray();
    }

    private static KlondikeBoard ArrangeOnePass(VerifiedDeal deal)
    {
        var original = KlondikeBoard.Restore(deal.Board);
        var stockOrder = new List<Card>();
        foreach (var action in deal.Actions)
        {
            if (action.From?.Pile == "waste")
                stockOrder.Add(original.Waste[^1] with { FaceUp = false });
            original = Replay(original, action, deal.DrawCount);
        }

        var start = KlondikeBoard.Restore(deal.Board).Copy();
        start.Stock.Clear();
        // Draw takes from the end. This order exposes each waste card when the solution needs it.
        start.Stock.AddRange(stockOrder.AsEnumerable().Reverse());
        var board = start;
        foreach (var action in deal.Actions.Where(action => action.Action == "move"))
        {
            if (action.From?.Pile == "waste")
                board = Replay(board, new("draw", null, null), deal.DrawCount);
            board = Replay(board, action, deal.DrawCount);
            if (board.IsWon)
                return start;
        }
        throw new InvalidOperationException("The arranged deal does not have a one-pass solution.");
    }

    private static KlondikeBoard Replay(KlondikeBoard board, VerifiedDealAction action, int drawCount) =>
        ScoredPlay.Apply(board, action.Action, action.From, action.To, action.Count, drawCount)?.Board
            ?? throw new InvalidOperationException("A verified solution contains an invalid move.");

    private static ILookup<int, VerifiedDeal> Load()
    {
        using var stream = typeof(VerifiedDeals).Assembly.GetManifestResourceStream("Joelitaire.VerifiedDeals")
            ?? throw new InvalidOperationException("Verified deals are missing.");
        var deals = JsonSerializer.Deserialize<VerifiedDeal[]>(stream)
            ?? throw new InvalidOperationException("Verified deals are unavailable.");
        foreach (var deal in deals)
        {
            var board = KlondikeBoard.Restore(deal.Board);
            foreach (var action in deal.Actions)
                board = Replay(board, action, deal.DrawCount);
            if (!board.IsWon)
                throw new InvalidOperationException("A stored solution does not complete its deal.");
        }

        var byDraw = deals.ToLookup(deal => deal.DrawCount);
        if (!byDraw.Contains(1) || !byDraw.Contains(3))
            throw new InvalidOperationException("Verified deals must cover both draw settings.");
        return byDraw;
    }
}

