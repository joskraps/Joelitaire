using Mediator;

namespace Joelitaire.Modules.Race;

public sealed class ChangeFriendshipHandler(FriendshipStore store) : ICommandHandler<ChangeFriendship, SocialOutcome>
{
    public async ValueTask<SocialOutcome> Handle(ChangeFriendship request, CancellationToken cancellationToken) =>
        await store.ChangeFriendAsync(request.Owner, request.Friend, request.Accept, cancellationToken).ConfigureAwait(false);
}
