namespace Joelitaire.Modules.Race;

internal static class RankedPeriod
{
    internal static DateTimeOffset Day(DateTimeOffset at) => at.UtcDateTime.Date;
    internal static DateTimeOffset Week(DateTimeOffset at) =>
        Day(at).AddDays(-(((int)at.UtcDateTime.DayOfWeek + 6) % 7));
}
