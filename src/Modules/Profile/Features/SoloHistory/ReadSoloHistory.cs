using Joelitaire.Foundations.Shared;

using Joelitaire.Modules.Solo;
using Mediator;

namespace Joelitaire.Modules.Profile;

public sealed record ReadSoloHistory(string Owner, int Page) : IQuery<SoloHistoryPage>, IPageQuery
{
    internal const int PageSize = 20;
}
