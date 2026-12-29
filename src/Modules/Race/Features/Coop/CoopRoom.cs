using System.Text.Json;
using Joelitaire.Modules.Gameplay;

namespace Joelitaire.Modules.Race;

internal sealed class CoopRoom
{
    private const int DisconnectedTurnSeconds = 15;
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string HostId { get; init; }
    public string? GuestId { get; set; }
    public bool HostReady { get; set; }
    public bool GuestReady { get; set; }
    public bool HostTurn { get; set; } = true;
    public bool HostConcedes { get; set; }
    public bool GuestConcedes { get; set; }
    public DateTimeOffset? HostContact { get; set; }
    public DateTimeOffset? GuestContact { get; set; }
    public DateTimeOffset? TurnStartedAt { get; set; }
    public DateTimeOffset? NextCheckAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public string Status { get; set; } = "lobby";
    public int Version { get; set; }
    public string? BoardState { get; set; }
    public bool Competitive { get; init; }
    public long HostScore { get; set; }
    public long GuestScore { get; set; }
    public long FoundationAwards { get; set; }
    public long WasteAwards { get; set; }
    public int IdleRecycles { get; set; }
    public int ConsecutivePasses { get; set; }
    public string? Winner { get; set; }
    public string? DecidedBy { get; set; }

    internal long Score(bool host) => GameScoring.ReportedScore(host ? HostScore : GuestScore, DecidedBy == "completed");
    internal string OutcomeFor(string player) => Status == "finished" ? Winner == "draw" ? "draw" :
        Winner == (HostId == player ? "host" : "guest") ? "won" : "lost" : Status;

    internal bool HasPlayer(string player) => HostId == player || GuestId == player;
    internal KlondikeBoard? Board() => BoardState is null ? null :
        KlondikeBoard.Restore(JsonSerializer.Deserialize<BoardSnapshot>(BoardState)!);
    internal bool IsConnected(bool host, DateTimeOffset now) => (host ? HostContact : GuestContact)?.AddSeconds(RaceTiming.DisconnectedAfterSeconds) > now;

    internal void Contact(bool host, DateTimeOffset now)
    {
        if (Status != "playing") return;
        if (host) HostContact = now;
        else GuestContact = now;
        ScheduleCheck();
    }

    internal void Advance(DateTimeOffset now)
    {
        if (Status != "playing") return;
        var hostExpired = HostContact!.Value.AddSeconds(RaceTiming.ForfeitAfterSeconds) <= now;
        var guestExpired = GuestContact!.Value.AddSeconds(RaceTiming.ForfeitAfterSeconds) <= now;
        if (hostExpired || guestExpired)
        {
            if (Competitive)
            {
                if (hostExpired && guestExpired) FinishCompetition(null, "abandoned", now);
                else FinishCompetition(hostExpired ? "guest" : "host", "forfeit", now);
            }
            else Finish("abandoned", now);
            Version++;
            return;
        }

        if (!IsConnected(HostTurn, now) && TurnStartedAt!.Value.AddSeconds(DisconnectedTurnSeconds) <= now)
        {
            ConsecutivePasses = 0;
            NextTurn(now);
            Version++;
        }
        ScheduleCheck();
    }

    internal bool Apply(string player, CoopCommand command, DateTimeOffset now)
    {
        var host = HostId == player;
        if (Status == "lobby")
        {
            switch (command.Action)
            {
                case "ready":
                case "unready":
                    if (host) HostReady = command.Action == "ready";
                    else GuestReady = command.Action == "ready";
                    break;
                case "start" when host && HostReady && GuestReady && GuestId is not null:
                    BoardState = JsonSerializer.Serialize(KlondikeBoard.Deal().Snapshot());
                    Status = "playing";
                    HostContact = GuestContact = TurnStartedAt = now;
                    ScheduleCheck();
                    break;
                case "leave":
                    Finish("cancelled", now);
                    break;
                default: return false;
            }
        }
        else if (Status == "playing")
        {
            switch (command.Action)
            {
                case "leave":
                    if (Competitive) FinishCompetition(host ? "guest" : "host", "forfeit", now);
                    else Finish("abandoned", now);
                    break;
                case "concede":
                case "withdraw":
                    if (Competitive)
                    {
                        if (command.Action == "withdraw") return false;
                        FinishCompetition(host ? "guest" : "host", "forfeit", now);
                        break;
                    }
                    if (host) HostConcedes = command.Action == "concede";
                    else GuestConcedes = command.Action == "concede";
                    if (HostConcedes && GuestConcedes) Finish("lost", now);
                    break;
                default:
                    if (HostTurn != host || !ApplyTurn(command, now)) return false;
                    break;
            }
        }
        else return false;

        Version++;
        return true;
    }

    private bool ApplyTurn(CoopCommand command, DateTimeOffset now)
    {
        var board = Board()!;
        var applied = command.Action switch
        {
            "draw" => board.Draw(),
            "recycle" => board.Recycle(),
            "move" => board.Move(command.From, command.To, command.Count ?? 1, revealExposedCard: false),
            "flip" => board.Flip(command.From),
            "pass" => true,
            _ => false,
        };
        if (!applied) return false;
        BoardState = JsonSerializer.Serialize(board.Snapshot());
        if (Competitive)
        {
            ScoreTurn(command, board);
            if (board.IsWon) FinishCompetitionByScore("completed", now);
            else if (ConsecutivePasses >= 2) FinishCompetitionByScore("passes", now);
            else if (IdleRecycles >= 2) FinishCompetitionByScore("stalled", now);
            else NextTurn(now);
        }
        else if (board.IsWon) Finish("won", now);
        else NextTurn(now);
        return true;
    }

    private void ScoreTurn(CoopCommand command, KlondikeBoard board)
    {
        long points = 0;
        ConsecutivePasses = command.Action == "pass" ? ConsecutivePasses + 1 : 0;
        if (command.Action == "recycle")
        {
            points = -20;
            IdleRecycles++;
        }
        else if (command.Action == "flip") points = 5;
        else if (command.Action == "move")
        {
            if (command.To is { Pile: "foundation", Index: { } foundation })
            {
                var mask = CardMask(board.Foundations[foundation][^1]);
                if ((FoundationAwards & mask) == 0) points += 10;
                FoundationAwards |= mask;
            }
            if (command.From?.Pile == "foundation") points -= 10;
            if (command.From?.Pile == "waste" && command.To is { Pile: "tableau", Index: { } tableau })
            {
                var mask = CardMask(board.Tableau[tableau][^1]);
                if ((WasteAwards & mask) == 0) points += 5;
                WasteAwards |= mask;
            }
        }
        if (points > 0) IdleRecycles = 0;
        if (HostTurn) HostScore += points;
        else GuestScore += points;
    }

    private static long CardMask(Card card) => 1L << ((int)card.Suit * 13 + card.Rank - 1);

    private void FinishCompetitionByScore(string reason, DateTimeOffset now) =>
        FinishCompetition(Score(true) == Score(false) ? "draw" : Score(true) > Score(false) ? "host" : "guest", reason, now);

    private void FinishCompetition(string? winner, string reason, DateTimeOffset now)
    {
        Winner = winner;
        DecidedBy = reason;
        Finish(winner is null ? "abandoned" : "finished", now);
    }

    private void NextTurn(DateTimeOffset now)
    {
        HostTurn = !HostTurn;
        TurnStartedAt = now;
        ScheduleCheck();
    }

    private void ScheduleCheck()
    {
        var contact = (HostTurn ? HostContact : GuestContact)!.Value.AddSeconds(RaceTiming.DisconnectedAfterSeconds);
        var turn = TurnStartedAt!.Value.AddSeconds(DisconnectedTurnSeconds);
        var passAt = contact > turn ? contact : turn;
        NextCheckAt = new[] { HostContact!.Value.AddSeconds(RaceTiming.ForfeitAfterSeconds), GuestContact!.Value.AddSeconds(RaceTiming.ForfeitAfterSeconds), passAt }.Min();
    }

    private void Finish(string status, DateTimeOffset now)
    {
        Status = status;
        CompletedAt = now;
        NextCheckAt = null;
    }
}
