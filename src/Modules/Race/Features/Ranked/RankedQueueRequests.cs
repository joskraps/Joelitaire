using FluentValidation;
using Mediator;

namespace Joelitaire.Modules.Race;

public sealed record ChangeRankedQueue(string Player, string Action, Guid? OfferId) : ICommand<RankedQueueStatus>;
public sealed record ReadRankedQueue(string Player) : IQuery<RankedQueueStatus>;
public sealed record RankedQueueStatus(string Status, Guid? MatchId = null, Guid? OfferId = null,
    DateTimeOffset? ReadyUntil = null, bool Accepted = false, DateTimeOffset? RetryAt = null);

public sealed class ChangeRankedQueueValidator : AbstractValidator<ChangeRankedQueue>
{
    public ChangeRankedQueueValidator()
    {
        RuleFor(request => request.Action).Must(action => action is "join" or "leave" or "accept" or "decline");
        RuleFor(request => request.OfferId).Must(id => id.HasValue && id != Guid.Empty)
            .When(request => request.Action is "accept" or "decline");
    }
}

public sealed class ChangeRankedQueueHandler(RankedMatchmaking queue)
    : ICommandHandler<ChangeRankedQueue, RankedQueueStatus>
{
    public async ValueTask<RankedQueueStatus> Handle(ChangeRankedQueue command, CancellationToken cancellationToken) =>
        await queue.ChangeAsync(command, cancellationToken).ConfigureAwait(false);
}

public sealed class ReadRankedQueueHandler(RankedMatchmaking queue)
    : IQueryHandler<ReadRankedQueue, RankedQueueStatus>
{
    public async ValueTask<RankedQueueStatus> Handle(ReadRankedQueue query, CancellationToken cancellationToken) =>
        await queue.ReadAsync(query.Player, cancellationToken).ConfigureAwait(false);
}
