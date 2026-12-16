namespace Joelitaire.Modules.Race;

internal sealed record BotMatchView(Guid Id, int Revision, string Difficulty, DateTimeOffset StartsAt,
    DateTimeOffset? Deadline, DateTimeOffset ServerTime, DateTimeOffset? PlayerEndedAt, string PlayerStatus,
    long? BotScore, int BotFoundations, string BotStatus, string? Winner, string? DecidedBy, BotMatchBoard? Game, DateTimeOffset? ClockStartedAt, int? CountdownMinutes)
{
    internal static BotMatchView Read(Guid id, int drawCount, BotExhibitionMatch match, DateTimeOffset now)
    {
        var player = match.Player;
        var game = now < match.StartsAt ? null : BotMatchBoard.Read(id, player, drawCount, match.Deadline, now,
            match.Winner is null ? "inProgress" : match.Winner == "player" ? "won" : "lost");


        return new(id, player.Version + match.Bot.Version + (game is null ? 0 : 1),
            match.Difficulty.ToString().ToLowerInvariant(), match.StartsAt, match.Deadline, now, player.EndedAt,
            player.Status, match.Bot.Score, match.Bot.Board.Foundations.Sum(pile => pile.Count), match.Bot.Status,
            match.Winner, match.DecidedBy, game, match.ClockStartedAt, match.CountdownMinutes);
    }
}
