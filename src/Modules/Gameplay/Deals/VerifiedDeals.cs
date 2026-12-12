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
                board = ScoredPlay.Apply(board, action.Action, action.From, action.To, action.Count, deal.DrawCount)?.Board
                    ?? throw new InvalidOperationException("A stored solution contains an invalid move.");
            if (!board.IsWon)
                throw new InvalidOperationException("A stored solution does not complete its deal.");
        }

        var byDraw = deals.ToLookup(deal => deal.DrawCount);
        if (!byDraw.Contains(1) || !byDraw.Contains(3))
            throw new InvalidOperationException("Verified deals must cover both draw settings.");
        return byDraw;
    }
}

