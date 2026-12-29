using Mediator;

namespace Joelitaire.Modules.Race;

public sealed record ReadRankedHistory(string Player, int Page) : IQuery<RankedHistoryPage>;
