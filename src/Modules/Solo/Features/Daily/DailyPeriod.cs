namespace Joelitaire.Modules.Solo;

internal static class DailyPeriod
{
    internal const int AttemptLimit = 3;

    internal static long AdjustScore(long score, bool won, int? attempt) =>
        won && attempt is 2 or 3 ? Math.Max(1000, score * (attempt == 2 ? 85 : 70) / 100) : score;

    internal static DateTimeOffset Start(DateTimeOffset now) => now.UtcDateTime.Date;
}
