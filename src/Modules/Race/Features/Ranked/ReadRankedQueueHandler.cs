using Mediator;

namespace Joelitaire.Modules.Race;

public sealed class ReadRankedQueueHandler(RankedMatchmaking queue)
    : IQueryHandler<ReadRankedQueue, RankedQueueStatus>
{
    public async ValueTask<RankedQueueStatus> Handle(ReadRankedQueue query, CancellationToken cancellationToken) =>
        await queue.ReadAsync(query.Player, cancellationToken).ConfigureAwait(false);
}
