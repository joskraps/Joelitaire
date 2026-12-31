using Mediator;

namespace Joelitaire.Modules.Race;

public sealed class SearchSocialPlayerHandler(FriendshipStore store) : IQueryHandler<SearchSocialPlayer, SocialOutcome>
{
    public async ValueTask<SocialOutcome> Handle(SearchSocialPlayer request, CancellationToken cancellationToken) =>
        await store.SearchAsync(request.Owner, request.Username, cancellationToken).ConfigureAwait(false);
}
