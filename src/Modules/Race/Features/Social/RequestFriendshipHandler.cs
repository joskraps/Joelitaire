using Mediator;

namespace Joelitaire.Modules.Race;

public sealed class RequestFriendshipHandler(FriendshipStore store) : ICommandHandler<RequestFriendship, SocialOutcome>
{
    public async ValueTask<SocialOutcome> Handle(RequestFriendship request, CancellationToken cancellationToken) =>
        await store.RequestAsync(request.Owner, request.Friend, cancellationToken).ConfigureAwait(false);
}
