using Mediator;

namespace Joelitaire.Modules.Race;

public sealed class SendGameInvitationHandler(GameInvitationStore store) : ICommandHandler<SendGameInvitation, SocialOutcome>
{
    public async ValueTask<SocialOutcome> Handle(SendGameInvitation request, CancellationToken cancellationToken) =>
        await store.SendInviteAsync(request.Owner, request.Friend, request.Mode, cancellationToken).ConfigureAwait(false);
}
