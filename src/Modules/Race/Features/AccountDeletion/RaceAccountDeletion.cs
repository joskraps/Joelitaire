using System.Data.Common;
using Joelitaire.Foundations.Persistence;

namespace Joelitaire.Modules.Race;

internal sealed class RaceAccountDeletion : IAccountDataDeletion
{
    public async Task<IReadOnlyList<string>> DeleteAsync(DbTransaction transaction, string player, string replacement,
        DateTimeOffset now, CancellationToken cancellation)
    {
        var affected = new List<string>();
        await using (var peers = AccountDeletionSql.Create(transaction, """
            SELECT [Peer] FROM (
                SELECT CASE WHEN [SenderId] = @player THEN [RecipientId] ELSE [SenderId] END AS [Peer]
                FROM [Friendships] WHERE [SenderId] = @player OR [RecipientId] = @player
                UNION
                SELECT CASE WHEN [SenderId] = @player THEN [RecipientId] ELSE [SenderId] END
                FROM [GameInvites] WHERE [SenderId] = @player OR [RecipientId] = @player
                UNION
                SELECT CASE WHEN [HostId] = @player THEN [GuestId] ELSE [HostId] END
                FROM [RaceRooms] WHERE [HostId] = @player OR [GuestId] = @player
                UNION
                SELECT CASE WHEN [HostId] = @player THEN [GuestId] ELSE [HostId] END
                FROM [CoopRooms] WHERE [HostId] = @player OR [GuestId] = @player
                UNION
                SELECT [PlayerId] FROM [RankedRaceQueue]
                WHERE [PlayerId] <> @player AND [OfferId] IN (
                    SELECT [OfferId] FROM [RankedRaceQueue] WHERE [PlayerId] = @player
                )
            ) AS [Peers] WHERE [Peer] IS NOT NULL AND [Peer] NOT LIKE 'deleted:%';
            """, player, replacement, now))
        await using (var reader = await peers.ExecuteReaderAsync(cancellation))
            while (await reader.ReadAsync(cancellation))
                affected.Add(reader.GetString(0));

        await using var command = AccountDeletionSql.Create(transaction, """
            DELETE FROM [Friendships] WHERE [SenderId] = @player OR [RecipientId] = @player;
            DELETE FROM [GameInvites] WHERE [SenderId] = @player OR [RecipientId] = @player;
            DELETE FROM [SocialPresence] WHERE [PlayerId] = @player;

            UPDATE [RankedRaceQueue] SET [OfferId] = NULL, [ReadyUntil] = NULL, [Accepted] = 0
            WHERE [PlayerId] <> @player AND [OfferId] IN (
                SELECT [OfferId] FROM [RankedRaceQueue] WHERE [PlayerId] = @player
            );
            DELETE FROM [RankedRaceQueue] WHERE [PlayerId] = @player;

            DELETE FROM [RaceCommandReceipts]
            WHERE [PlayerId] = @player OR [MatchId] IN (
                SELECT [Id] FROM [BotMatches] WHERE [OwnerId] = @player
                UNION
                SELECT [Id] FROM [RaceRooms] WHERE ([HostId] = @player OR [GuestId] = @player)
                    AND ([CompletedAt] IS NULL OR [GuestId] IS NULL OR [HostId] LIKE 'deleted:%' OR [GuestId] LIKE 'deleted:%')
                UNION
                SELECT [Id] FROM [CoopRooms] WHERE ([HostId] = @player OR [GuestId] = @player)
                    AND ([CompletedAt] IS NULL OR [GuestId] IS NULL OR [HostId] LIKE 'deleted:%' OR [GuestId] LIKE 'deleted:%')
            );
            DELETE FROM [BotMatches] WHERE [OwnerId] = @player;

            DELETE FROM [RaceRooms] WHERE ([HostId] = @player OR [GuestId] = @player)
                AND ([GuestId] IS NULL OR [HostId] LIKE 'deleted:%' OR [GuestId] LIKE 'deleted:%'
                    OR ([CompletedAt] IS NULL AND [IsRanked] = 0));
            UPDATE [RaceRooms] SET
                [RankedWinner] = CASE WHEN [CompletedAt] IS NULL THEN 'void' ELSE [RankedWinner] END,
                [MatchState] = CASE WHEN [CompletedAt] IS NULL THEN NULL ELSE [MatchState] END,
                [CompletedAt] = COALESCE([CompletedAt], @now),
                [NextUpdateAt] = NULL,
                [HostId] = CASE WHEN [HostId] = @player THEN @replacement ELSE [HostId] END,
                [GuestId] = CASE WHEN [GuestId] = @player THEN @replacement ELSE [GuestId] END
            WHERE [HostId] = @player OR [GuestId] = @player;

            DELETE FROM [CoopRooms] WHERE ([HostId] = @player OR [GuestId] = @player)
                AND ([GuestId] IS NULL OR [HostId] LIKE 'deleted:%' OR [GuestId] LIKE 'deleted:%' OR [Status] = 'lobby');
            UPDATE [CoopRooms] SET
                [Status] = CASE WHEN [CompletedAt] IS NULL THEN 'abandoned' ELSE [Status] END,
                [Winner] = CASE WHEN [CompletedAt] IS NULL THEN NULL ELSE [Winner] END,
                [DecidedBy] = CASE WHEN [CompletedAt] IS NULL AND [Competitive] = 1 THEN 'abandoned' ELSE [DecidedBy] END,
                [Version] = [Version] + 1,
                [CompletedAt] = COALESCE([CompletedAt], @now),
                [NextCheckAt] = NULL,
                [HostId] = CASE WHEN [HostId] = @player THEN @replacement ELSE [HostId] END,
                [GuestId] = CASE WHEN [GuestId] = @player THEN @replacement ELSE [GuestId] END
            WHERE [HostId] = @player OR [GuestId] = @player;
            """, player, replacement, now);
        await command.ExecuteNonQueryAsync(cancellation);
        return affected;
    }
}
