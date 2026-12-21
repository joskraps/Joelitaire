using System.Data.Common;
using Joelitaire.Foundations.Persistence;

namespace Joelitaire.Foundations.Eventing;

internal sealed class EventingAccountDeletion : IAccountDataDeletion
{
    public async Task<IReadOnlyList<string>> DeleteAsync(DbTransaction transaction, string player, string replacement,
        DateTimeOffset now, CancellationToken cancellation)
    {
        await using var command = AccountDeletionSql.Create(transaction, """
            DELETE FROM [EventInbox] WHERE [Id] IN (
                SELECT [Id] FROM [EventOutbox]
                WHERE JSON_VALUE(CASE WHEN ISJSON([Payload]) = 1 THEN [Payload] END, '$.PlayerId') = @player
            );
            DELETE FROM [EventOutbox]
            WHERE JSON_VALUE(CASE WHEN ISJSON([Payload]) = 1 THEN [Payload] END, '$.PlayerId') = @player;
            """, player, replacement, now);
        await command.ExecuteNonQueryAsync(cancellation);
        return [];
    }
}
