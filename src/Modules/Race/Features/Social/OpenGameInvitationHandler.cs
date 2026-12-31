using Mediator;

namespace Joelitaire.Modules.Race;

public sealed class OpenGameInvitationHandler(GameInvitationStore store) : ICommandHandler<OpenGameInvitation, SocialOutcome>
{
    public async ValueTask<SocialOutcome> Handle(OpenGameInvitation request, CancellationToken cancellationToken) =>
        await store.OpenAsync(request.Owner, request.Id, cancellationToken).ConfigureAwait(false);
}
