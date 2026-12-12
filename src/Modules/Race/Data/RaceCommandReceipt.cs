using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

internal sealed class RaceCommandReceipt
{
    public Guid MatchId { get; init; }
    public required string PlayerId { get; init; }
    public Guid CommandId { get; init; }
    public required string Request { get; init; }
    public required string Response { get; init; }

    internal static async Task<(TView? View, bool Accepted, bool Replay)> ExecuteAsync<TView>(
        RaceDb db, Guid matchId, string player, BotMatchCommand command,
        Func<Task<(TView? View, bool Accepted)>> apply, CancellationToken cancellation) where TView : class
    {
        var request = JsonSerializer.Serialize(command);
        return await db.Database.CreateExecutionStrategy().ExecuteAsync<(TView? View, bool Accepted, bool Replay)>(async _ =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
            var receipt = await db.CommandReceipts.AsNoTracking().SingleOrDefaultAsync(item =>
                item.MatchId == matchId && item.PlayerId == player && item.CommandId == command.CommandId, cancellation);
            if (receipt is not null)
            {
                if (receipt.Request != request)
                    throw new CommandIdReusedException();

                return (JsonSerializer.Deserialize<TView>(receipt.Response), true, true);
            }

            var (view, accepted) = await apply();
            if (accepted && view is not null)
            {
                db.CommandReceipts.Add(new RaceCommandReceipt
                {
                    MatchId = matchId, PlayerId = player, CommandId = command.CommandId,
                    Request = request, Response = JsonSerializer.Serialize(view),
                });
                await db.SaveChangesAsync(cancellation);
            }

            await transaction.CommitAsync(cancellation);
            return (view, accepted, false);
        }, cancellation);
    }
}
