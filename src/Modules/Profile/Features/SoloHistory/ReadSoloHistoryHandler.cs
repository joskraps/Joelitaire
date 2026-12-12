using Mediator;
using Joelitaire.Modules.Solo;

namespace Joelitaire.Modules.Profile;

public sealed class ReadSoloHistoryHandler(SoloResultsReader results) : IQueryHandler<ReadSoloHistory, SoloHistoryPage>
{
    public async ValueTask<SoloHistoryPage> Handle(ReadSoloHistory query, CancellationToken cancellation) =>
        await results.ReadHistoryAsync(query.Owner, (query.Page - 1) * ReadSoloHistory.PageSize,
            ReadSoloHistory.PageSize, cancellation).ConfigureAwait(false);
}
