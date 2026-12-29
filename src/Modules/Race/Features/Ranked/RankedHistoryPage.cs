namespace Joelitaire.Modules.Race;

public sealed record RankedHistoryPage(IEnumerable<RankedHistoryEntry> Games, bool HasMore);
