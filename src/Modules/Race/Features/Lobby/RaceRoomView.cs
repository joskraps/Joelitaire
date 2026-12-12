namespace Joelitaire.Modules.Race;

internal sealed record RaceRoomView(Guid Id, bool IsHost, bool GuestJoined, bool HostReady, bool GuestReady,
    int DrawCount, int? CountdownMinutes, bool GuaranteedSolvable, string Revision, DateTimeOffset? StartsAt)
{
    public static RaceRoomView From(RaceRoom room, string player) =>
        new(room.Id, room.HostId == player, room.GuestId is not null, room.HostReady, room.GuestReady,
            room.DrawCount, room.CountdownMinutes, room.GuaranteedSolvable, Convert.ToHexString(room.Version), room.StartsAt);
}
