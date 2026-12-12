namespace Joelitaire.Modules.Solo;

internal static class WeeklyPeriod
{
    internal const int AttemptLimit = 5;

    internal static DateTimeOffset Start(DateTimeOffset now)
    {
        var day = now.UtcDateTime.Date;
        return day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
    }
}
