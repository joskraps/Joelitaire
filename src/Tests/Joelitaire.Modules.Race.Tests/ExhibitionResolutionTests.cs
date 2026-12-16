using Joelitaire.Modules.Gameplay;
using Xunit;

namespace Joelitaire.Modules.Race.Tests;

public sealed class ExhibitionResolutionTests
{
    private static readonly DateTimeOffset Start = DateTimeOffset.UnixEpoch;

    [Fact]
    public async Task First_valid_completion_wins_when_receipts_share_a_timestamp()
    {
        var clock = new FixedClock(Start);
        var queue = new RaceReceiptQueue(clock);
        var room = Guid.NewGuid();
        var host = new RaceRun(OneMoveFromWinning(), 1);
        var guest = new RaceRun(OneMoveFromWinning(), 1);
        var match = new PlayerRaceMatch(host, guest, null, null);
        var finish = new BotAction("move", new("waste", null), new("foundation", 0));

        Task<bool> Submit(RaceRun run, BotAction action) => queue.Enqueue(room, CancellationToken.None, receipt =>
        {
            var accepted = match.Winner is null && run.Apply(action, receipt.At);
            if (accepted)
                match.Resolve(receipt.At);
            return Task.FromResult(accepted);
        });

        var invalid = Submit(host, new("draw"));
        var winning = Submit(guest, finish);
        var later = Submit(host, finish);

        Assert.False(await invalid);
        Assert.True(await winning);
        Assert.False(await later);
        Assert.Equal("guest", match.Winner);
        Assert.Equal("completion", match.DecidedBy);
        Assert.Equal("opponentCompleted", host.Status);
        Assert.Equal(Start, guest.EndedAt);
    }

    [Fact]
    public void Completion_outranks_a_higher_scoring_concession()
    {
        var host = new RaceRun(OneMoveFromWinning(), 1, startedBeforeScoringCutover: true);
        var other = new RaceRun(OneMoveFromWinning(), 1, startedBeforeScoringCutover: true);
        var guest = RaceRun.Restore(other.Snapshot() with { Score = 100 }, 1, startedBeforeScoringCutover: true);
        var match = new PlayerRaceMatch(host, guest, null, null);

        Assert.True(guest.Apply(new("concede"), Start));
        match.Resolve(Start);
        Assert.Null(match.Winner);
        Assert.True(host.Apply(new("move", new("waste", null), new("foundation", 0)), Start.AddSeconds(1)));
        match.Resolve(Start.AddSeconds(1));
        Assert.True(guest.Score > host.Score);
        Assert.Equal("host", match.Winner);
        Assert.Equal("completion", match.DecidedBy);
    }

    [Fact]
    public void Guest_first_draw_starts_both_clocks_and_restores_the_shared_deadline()
    {
        var room = new RaceRoom { HostId = "host", GuestId = "guest", CountdownMinutes = 1 };
        room.Begin(Start);
        var now = Start.AddMinutes(5);
        var match = room.RestoreMatch();
        room.Contact(true, now);
        room.Contact(false, now);
        room.Advance(match, now);
        Assert.Null(room.Deadline(match));
        Assert.False(match.Apply(true, new("undo"), now));
        Assert.Null(room.Deadline(match));

        Assert.True(match.Apply(false, new("draw"), now));
        Assert.True(match.Apply(false, new("undo"), now.AddSeconds(2)));
        room.SaveMatch(match, now.AddSeconds(2));

        var saved = room.RestoreMatch();
        var host = PlayerRaceView.Read(room, saved, true, now.AddSeconds(5));
        var guest = PlayerRaceView.Read(room, saved, false, now.AddSeconds(5));
        Assert.Equal(now, host.ClockStartedAt);
        Assert.Equal(now.AddMinutes(1), host.Deadline);
        Assert.Equal(host.Deadline, guest.Deadline);
    }

    [Fact]
    public void Receipt_at_the_countdown_deadline_cannot_finish()
    {
        var room = new RaceRoom { HostId = "host", GuestId = "guest", CountdownMinutes = 1 };
        room.Begin(Start);
        var match = new PlayerRaceMatch(new(OneMoveFromWinning(), 1), new(OneMoveFromWinning(), 1), null, null);
        var deadline = room.Deadline(match)!.Value;
        room.Contact(true, deadline.AddSeconds(-1));
        room.Contact(false, deadline.AddSeconds(-1));

        room.Advance(match, deadline.AddTicks(-1));
        Assert.Null(match.Host.EndedAt);
        room.Advance(match, deadline);
        Assert.False(match.Host.Apply(new("move", new("waste", null), new("foundation", 0)), deadline));
        Assert.Equal("timedOut", match.Host.Status);
        Assert.Equal(deadline, match.Host.EndedAt);
        Assert.Equal("draw", match.Winner);
        Assert.Equal("points", match.DecidedBy);
    }

    [Fact]
    public void Universal_score_keeps_completion_above_any_unfinished_run()
    {
        Assert.Equal(-999, GameScoring.ReportedScore(long.MinValue, false));
        Assert.Equal(999, GameScoring.ReportedScore(long.MaxValue, false));
        Assert.Equal(1001, GameScoring.ReportedScore(long.MinValue, true));
        Assert.Equal(2999, GameScoring.ReportedScore(long.MaxValue, true));

        var initial = new RaceRun(OneMoveFromWinning(), 1);
        var run = RaceRun.Restore(initial.Snapshot() with { Score = -1500 }, 1);
        Assert.Equal(-999, run.Score);
        Assert.True(run.Apply(new("move", new("waste", null), new("foundation", 0)), Start));
        Assert.Equal(1001, run.Score);
        Assert.Equal(1001, RaceRun.Restore(run.Snapshot(), 1).Score);
        Assert.False(run.Apply(new("move", new("waste", null), new("foundation", 0)), Start));
        Assert.Equal(1001, run.Score);
    }

    private static KlondikeBoard OneMoveFromWinning()
    {
        var board = new KlondikeBoard();
        foreach (var suit in Enum.GetValues<Suit>())
        {
            var limit = suit == Suit.Clubs ? 12 : 13;
            board.Foundations[(int)suit].AddRange(Enumerable.Range(1, limit).Select(rank => new Card(suit, rank, true)));
        }

        board.Waste.Add(new Card(Suit.Clubs, 13, true));
        return board;
    }

    private sealed class FixedClock(DateTimeOffset at) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => at;
    }
}
