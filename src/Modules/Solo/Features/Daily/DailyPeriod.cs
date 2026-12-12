namespace Joelitaire.Modules.Solo;

internal static class DailyPeriod
{
    internal static DateTimeOffset Start(DateTimeOffset now) => now.UtcDateTime.Date;
}
