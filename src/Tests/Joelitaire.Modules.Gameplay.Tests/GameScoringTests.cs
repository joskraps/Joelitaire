using Xunit;

namespace Joelitaire.Modules.Gameplay.Tests;

public sealed class GameScoringTests
{
    [Theory]
    [InlineData(-5_000, false, -999)]
    [InlineData(5_000, false, 999)]
    [InlineData(-5_000, true, 1001)]
    [InlineData(5_000, true, 2999)]
    [InlineData(120, true, 2120)]
    public void Completion_bonus_is_applied_after_clamping(long raw, bool completed, long expected) =>
        Assert.Equal(expected, GameScoring.ReportedScore(raw, completed));

    [Theory]
    [InlineData(1, 1, false, false, 15)]
    [InlineData(-1, 0, true, false, -5)]
    [InlineData(0, 0, false, true, -20)]
    [InlineData(0, 0, false, false, 0)]
    public void Move_costs_follow_the_scoring_spec(int foundation, int revealed, bool waste, bool recycle, long expected) =>
        Assert.Equal(expected, GameScoring.CardPlay(foundation, revealed, waste, recycle));

    [Fact]
    public void Timed_win_bonus_uses_only_complete_ten_second_intervals()
    {
        var now = DateTimeOffset.UnixEpoch;
        Assert.Equal(0, GameScoring.TimedWinBonus(null, now));
        Assert.Equal(0, GameScoring.TimedWinBonus(now.AddSeconds(-1), now));
        Assert.Equal(0, GameScoring.TimedWinBonus(now.AddSeconds(9), now));
        Assert.Equal(2, GameScoring.TimedWinBonus(now.AddSeconds(29), now));
    }
}
