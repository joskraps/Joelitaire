using System.Text.Json;

namespace Joelitaire.Modules.Race;

internal sealed class RaceRoom
{
    internal const int ScreenLoadSeconds = 30;
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string HostId { get; init; }
    public bool IsRanked { get; init; }
    public string? RankedWinner { get; private set; }
    public string? GuestId { get; set; }
    public int DrawCount { get; set; } = 1;
    public int? CountdownMinutes { get; set; } = 10;
    public bool GuaranteedSolvable { get; set; }
    public bool HostReady { get; set; }
    public bool GuestReady { get; set; }
    public bool StartedBeforeScoringCutover { get; private set; }
    public DateTimeOffset? StartsAt { get; private set; }
    public DateTimeOffset? HostContact { get; private set; }
    public DateTimeOffset? GuestContact { get; private set; }
    public DateTimeOffset? NextUpdateAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public string? MatchState { get; private set; }
    public byte[] Version { get; set; } = [];

    public bool HasPlayer(string player) => HostId == player || GuestId == player;

    public DateTimeOffset? Deadline(PlayerRaceMatch match) =>
        CountdownMinutes is { } minutes && StartsAt is { } start ? match.ClockStart(start)?.AddMinutes(minutes) : null;

    public void Begin(DateTimeOffset now)
    {
        StartsAt = now.AddSeconds(RaceTiming.StartCountdownSeconds);
        HostContact = GuestContact = StartsAt;
        var deal = ExhibitionDeals.Choose(DrawCount, GuaranteedSolvable);
        SaveMatch(new(new(deal.Copy(), DrawCount), new(deal.Copy(), DrawCount), null, null, clockStartsOnPlay: true), now);
    }

    public void PrepareRanked(DateTimeOffset now)
    {
        var deal = ExhibitionDeals.Choose(DrawCount, GuaranteedSolvable);
        var match = new PlayerRaceMatch(new(deal.Copy(), DrawCount), new(deal.Copy(), DrawCount), null, null);
        MatchState = JsonSerializer.Serialize(match.Snapshot());
        NextUpdateAt = now.AddSeconds(ScreenLoadSeconds);
    }

    public bool AcknowledgeScreen(bool host, DateTimeOffset now)
    {
        if (host) HostContact ??= now;
        else GuestContact ??= now;
        return HostContact is not null && GuestContact is not null;
    }

    public void ScheduleRankedStart(DateTimeOffset startsAt)
    {
        StartsAt = startsAt;
        HostContact = GuestContact = startsAt;
        NextUpdateAt = startsAt;
    }

    public PlayerRaceMatch RestoreMatch()
    {
        var state = JsonSerializer.Deserialize<PlayerRaceSnapshot>(MatchState!)!;
        return new(RaceRun.Restore(state.Host, DrawCount, StartedBeforeScoringCutover), RaceRun.Restore(state.Guest, DrawCount, StartedBeforeScoringCutover), state.Winner, state.DecidedBy,
            state.ClockStartsOnPlay, state.ClockStartedAt);
    }

    public void VoidRankedMatch(DateTimeOffset now)
    {
        RankedWinner = "void";
        CompletedAt = now;
        NextUpdateAt = null;
    }

    public bool IsDisconnected(bool host, DateTimeOffset now) => StartsAt != null && LastContact(host).AddSeconds(RaceTiming.DisconnectedAfterSeconds) <= now;

    public void Contact(bool host, DateTimeOffset now)
    {
        if (now < StartsAt)
            return;
        if (host)
            HostContact = now;
        else
            GuestContact = now;
    }

    public void Advance(PlayerRaceMatch match, DateTimeOffset now)
    {
        if (match.Winner is not null)
            return;
        var deadline = Deadline(match);
        AdvanceRun(match.Host, LastContact(true), now, deadline);
        AdvanceRun(match.Guest, LastContact(false), now, deadline);
        match.Resolve(now);
    }

    public void SaveMatch(PlayerRaceMatch match, DateTimeOffset now)
    {
        MatchState = JsonSerializer.Serialize(match.Snapshot());
        if (match.Winner is not null)
        {
            if (IsRanked) RankedWinner = match.Winner;
            CompletedAt = match.Host.EndedAt > match.Guest.EndedAt ? match.Host.EndedAt : match.Guest.EndedAt;
            NextUpdateAt = null;
            return;
        }

        if (now < StartsAt)
        {
            NextUpdateAt = StartsAt;
            return;
        }

        var next = new[] { Deadline(match), NextPresenceUpdate(match.Host, true, now), NextPresenceUpdate(match.Guest, false, now) }
            .OfType<DateTimeOffset>().ToArray();
        NextUpdateAt = next.Length == 0 ? null : next.Min();
    }

    private DateTimeOffset LastContact(bool host) => (host ? HostContact : GuestContact)!.Value;

    private DateTimeOffset? NextPresenceUpdate(RaceRun run, bool host, DateTimeOffset now)
    {
        if (run.EndedAt is not null)
            return null;
        var lostAt = LastContact(host).AddSeconds(RaceTiming.DisconnectedAfterSeconds);
        return lostAt > now ? lostAt : lostAt.AddSeconds(RaceTiming.ReconnectGraceSeconds);
    }

    private static void AdvanceRun(RaceRun run, DateTimeOffset contact, DateTimeOffset now, DateTimeOffset? deadline)
    {
        var forfeit = contact.AddSeconds(RaceTiming.ForfeitAfterSeconds);
        if (deadline is { } end && end <= now && end <= forfeit)
            run.End("timedOut", end);
        else if (forfeit <= now)
            run.End("conceded", forfeit);
    }
}
