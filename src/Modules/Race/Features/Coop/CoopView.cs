namespace Joelitaire.Modules.Race;

internal sealed record CoopView(Guid Id, int Version, string Status, bool IsHost, bool GuestJoined,
    bool HostReady, bool GuestReady, bool YourTurn, bool PartnerConnected, bool YouConcede, bool PartnerConcedes, CoopBoard? Game,
    bool Competitive = false, long? YourScore = null, long? OpponentScore = null, string? DecidedBy = null)
{
    internal static CoopView Read(CoopRoom room, string player, DateTimeOffset now)
    {
        var host = room.HostId == player;
        return new(room.Id, room.Version, room.OutcomeFor(player), host, room.GuestId is not null, room.HostReady, room.GuestReady,
            room.Status == "playing" && room.HostTurn == host, room.IsConnected(!host, now),
            host ? room.HostConcedes : room.GuestConcedes, host ? room.GuestConcedes : room.HostConcedes, CoopBoard.From(room),
            room.Competitive, room.Competitive ? room.Score(host) : null, room.Competitive ? room.Score(!host) : null, room.DecidedBy);
    }
}
