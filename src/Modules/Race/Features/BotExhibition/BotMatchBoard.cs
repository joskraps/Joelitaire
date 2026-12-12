namespace Joelitaire.Modules.Race;

internal sealed record BotMatchBoard(Guid Id, int Version, string Outcome, bool CanUndo, int DrawCount,
    DateTimeOffset? Deadline, DateTimeOffset ServerTime, long? Score, bool TimedOut,
    BotMatchCard[] WasteCards, int StockCount, int WasteCount, BotMatchCard? WasteTop,
    BotMatchCard?[][] Tableau, BotMatchCard?[] Foundations)
{
    internal static BotMatchBoard Read(Guid id, RaceRun player, int drawCount, DateTimeOffset? deadline,
        DateTimeOffset now, string outcome)
    {
        var board = player.Board;
        return new(id, player.Version, outcome, player.CanUndo, drawCount, deadline, now, player.Score,
            player.Status == "timedOut", board.Waste.TakeLast(drawCount).Select(BotMatchCard.From).ToArray(),
            board.Stock.Count, board.Waste.Count, board.Waste.Count == 0 ? null : BotMatchCard.From(board.Waste[^1]),
            board.Tableau.Select(pile => pile.Select(card => card.FaceUp ? BotMatchCard.From(card) : null).ToArray()).ToArray(),
            board.Foundations.Select(pile => pile.Count == 0 ? null : BotMatchCard.From(pile[^1])).ToArray());
    }
}
