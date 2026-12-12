namespace Joelitaire.Modules.Gameplay;

public static class GameScoring
{
    public static long ReportedScore(long rawScore, bool completed) =>
        Math.Clamp(rawScore, -999, 999) + (completed ? 2_000 : 0);

    public static long CardPlay(int foundationDelta, int revealed, bool fromWasteToTableau, bool recycled) =>
        10L * foundationDelta + 5L * revealed + (fromWasteToTableau ? 5 : 0) - (recycled ? 20 : 0);

    public static long TimedWinBonus(DateTimeOffset? deadline, DateTimeOffset now) =>
        deadline is { } end && end > now ? (long)((end - now).TotalSeconds / 10) : 0;
}
