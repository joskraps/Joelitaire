using Mediator;

namespace Joelitaire.Modules.Race;

public sealed class RespondToGameInvitationHandler(GameInvitationStore store) : ICommandHandler<RespondToGameInvitation, SocialOutcome>
{
    public async ValueTask<SocialOutcome> Handle(RespondToGameInvitation request, CancellationToken cancellationToken) =>
        await store.RespondAsync(request.Owner, request.Id, request.Accept, cancellationToken).ConfigureAwait(false);
}
