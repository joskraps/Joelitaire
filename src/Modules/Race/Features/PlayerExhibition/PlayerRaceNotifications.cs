using Joelitaire.Foundations.Web;

namespace Joelitaire.Modules.Race;

internal sealed class PlayerRaceNotifications(RealtimePublisher realtime)
{
    internal async Task PublishAsync(RaceRoom room, PlayerRaceMatch? match, DateTimeOffset now)
    {
        await realtime.PublishAsync(room.HostId, new(Guid.NewGuid(), "race.player", match is null ? PlayerRaceView.Void(room, now) : PlayerRaceView.Read(room, match, true, now)),
            CancellationToken.None);
        await realtime.PublishAsync(room.GuestId!, new(Guid.NewGuid(), "race.player", match is null ? PlayerRaceView.Void(room, now) : PlayerRaceView.Read(room, match, false, now)),
            CancellationToken.None);
    }
}
