using Mediator;

namespace Joelitaire.Modules.Race;

public sealed class ChangeRankedQueueHandler(RankedMatchmaking queue)
    : ICommandHandler<ChangeRankedQueue, RankedQueueStatus>
{
    public async ValueTask<RankedQueueStatus> Handle(ChangeRankedQueue command, CancellationToken cancellationToken) =>
        await queue.ChangeAsync(command, cancellationToken).ConfigureAwait(false);
}
