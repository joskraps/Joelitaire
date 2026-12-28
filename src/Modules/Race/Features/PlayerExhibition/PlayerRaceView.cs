namespace Joelitaire.Modules.Race;

internal sealed record PlayerRaceView(Guid Id, string Revision, DateTimeOffset? StartsAt, DateTimeOffset? Deadline,
    DateTimeOffset ServerTime, DateTimeOffset? PlayerEndedAt, string PlayerStatus, long? OpponentScore,
    int OpponentFoundations, string OpponentStatus, string? Winner, string? DecidedBy, BotMatchBoard? Game,
    DateTimeOffset? ClockStartedAt, int? CountdownMinutes)
{
    internal static PlayerRaceView Void(RaceRoom room, DateTimeOffset now) =>
        new(room.Id, Convert.ToHexString(room.Version), room.StartsAt, null, now,
            room.CompletedAt, "void", null, 0, "void", "void", null, null, null, room.CountdownMinutes);

    internal static PlayerRaceView Read(RaceRoom room, PlayerRaceMatch match, bool isHost, DateTimeOffset now)
    {
        var player = match.Run(isHost);
        var opponent = match.Run(!isHost);
        var winner = match.Winner is null or "draw" ? match.Winner : match.Winner == (isHost ? "host" : "guest") ? "player" : "opponent";
        var deadline = room.Deadline(match);
        var boardReadyAt = room.StartsAt;
        return new(room.Id, Convert.ToHexString(room.Version), boardReadyAt, deadline, now,
            player.EndedAt, player.Status, opponent.Score, opponent.Board.Foundations.Sum(pile => pile.Count),
            opponent.EndedAt is null && room.IsDisconnected(!isHost, now) ? "reconnecting" : opponent.Status,
            winner, match.DecidedBy, boardReadyAt is null || now < boardReadyAt ? null : BotMatchBoard.Read(room.Id, player, room.DrawCount,
                deadline, now, winner is null ? "inProgress" : winner == "player" ? "won" : "lost"),
            boardReadyAt is { } start ? match.ClockStart(start) : null, room.CountdownMinutes);
    }
}
