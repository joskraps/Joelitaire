using Mediator;

namespace Joelitaire.Modules.Race;

public sealed class RecordSocialPresenceHandler(SocialPresenceStore store) : ICommandHandler<RecordSocialPresence, SocialOutcome>
{
    public async ValueTask<SocialOutcome> Handle(RecordSocialPresence request, CancellationToken cancellationToken) =>
        await store.PresenceAsync(request.Owner, cancellationToken).ConfigureAwait(false);
}
