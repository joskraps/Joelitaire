using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

public sealed class ReadRankedHistoryHandler(RaceDb db) : IQueryHandler<ReadRankedHistory, RankedHistoryPage>
{
    public async ValueTask<RankedHistoryPage> Handle(ReadRankedHistory query, CancellationToken cancellationToken)
    {
        var rooms = await db.Rooms.AsNoTracking().Where(room => room.IsRanked && room.CompletedAt != null &&
                (room.HostId == query.Player || room.GuestId == query.Player))
            .OrderByDescending(room => room.CompletedAt).ThenByDescending(room => room.Id)
            .Skip((query.Page - 1) * 20).Take(21).ToListAsync(cancellationToken).ConfigureAwait(false);
        return new(rooms.Take(20).Select(room =>
        {
            var host = query.Player == room.HostId;
            var match = room.RankedWinner == "void" ? null : room.RestoreMatch();
            var result = room.RankedWinner is "void" or "draw" ? room.RankedWinner :
                room.RankedWinner == (host ? "host" : "guest") ? "won" : "lost";
            return new RankedHistoryEntry(room.Id, room.StartsAt ?? room.CompletedAt!.Value, room.CompletedAt!.Value,
                result, match?.Run(host).Score, match?.DecidedBy);
        }), rooms.Count > 20);
    }
}
