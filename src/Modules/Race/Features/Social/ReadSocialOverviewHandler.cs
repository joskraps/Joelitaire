using Mediator;

namespace Joelitaire.Modules.Race;

public sealed class ReadSocialOverviewHandler(SocialOverviewReader store) : IQueryHandler<ReadSocialOverview, SocialView>
{
    public async ValueTask<SocialView> Handle(ReadSocialOverview request, CancellationToken cancellationToken) =>
        await store.ReadAsync(request.Owner, cancellationToken).ConfigureAwait(false);
}
