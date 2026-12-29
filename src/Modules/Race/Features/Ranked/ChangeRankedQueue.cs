using Mediator;

namespace Joelitaire.Modules.Race;

public sealed record ChangeRankedQueue(string Player, string Action, Guid? OfferId) : ICommand<RankedQueueStatus>;
