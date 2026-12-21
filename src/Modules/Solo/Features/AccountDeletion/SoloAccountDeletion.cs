using System.Data.Common;
using Joelitaire.Foundations.Persistence;

namespace Joelitaire.Modules.Solo;

internal sealed class SoloAccountDeletion : IAccountDataDeletion
{
    public async Task<IReadOnlyList<string>> DeleteAsync(DbTransaction transaction, string player, string replacement,
        DateTimeOffset now, CancellationToken cancellation)
    {
        // Solo command receipts cascade from the game foreign key.
        await using var command = AccountDeletionSql.Create(transaction, """
            DELETE FROM [SoloBadgeAwards] WHERE [OwnerId] = @player;
            DELETE FROM [SoloGames] WHERE [OwnerId] = @player;
            """, player, replacement, now);
        await command.ExecuteNonQueryAsync(cancellation);
        return [];
    }
}
