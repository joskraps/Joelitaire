namespace Joelitaire.Modules.Race;

internal sealed record CoopBoard(int DrawCount, int StockCount, int WasteCount, BotMatchCard? WasteTop,
    BotMatchCard[] WasteCards, BotMatchCard?[][] Tableau, BotMatchCard?[] Foundations)
{
    internal static CoopBoard? From(CoopRoom room)
    {
        var board = room.Board();
        if (board is null) return null;
        var waste = board.Waste.TakeLast(1).Select(BotMatchCard.From).ToArray();
        return new(1, board.Stock.Count, board.Waste.Count, waste.FirstOrDefault(), waste,
            board.Tableau.Select(pile => pile.Select(card => card.FaceUp ? BotMatchCard.From(card) : null).ToArray()).ToArray(),
            board.Foundations.Select(pile => pile.Count == 0 ? null : BotMatchCard.From(pile[^1])).ToArray());
    }
}
