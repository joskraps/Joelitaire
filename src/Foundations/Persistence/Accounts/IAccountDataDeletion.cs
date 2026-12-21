using System.Data.Common;

namespace Joelitaire.Foundations.Persistence;

public interface IAccountDataDeletion
{
    Task<IReadOnlyList<string>> DeleteAsync(DbTransaction transaction, string player, string replacement,
        DateTimeOffset now, CancellationToken cancellation);
}
