using Mediator;

namespace Joelitaire.Modules.Race;

public sealed record ReadRankedQueue(string Player) : IQuery<RankedQueueStatus>;
