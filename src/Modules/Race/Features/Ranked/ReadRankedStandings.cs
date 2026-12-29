using Mediator;

namespace Joelitaire.Modules.Race;

public sealed record ReadRankedStandings(string Player, DateOnly? Week, int Page) : IQuery<RankedLadder>;
