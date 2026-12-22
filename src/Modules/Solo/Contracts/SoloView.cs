namespace Joelitaire.Modules.Solo;

public sealed record SoloView(
    Guid Id, int Version, string Outcome, bool CanUndo, int StockCount, int WasteCount,
    CardView? WasteTop, CardView?[][] Tableau, CardView?[] Foundations,
    int DrawCount, DateTimeOffset? Deadline, DateTimeOffset ServerTime, long? Score, bool TimedOut,
    CardView[] WasteCards, int? TimerMinutes = null, ChallengeProgress? Challenge = null, int? DailyAttempt = null, bool DailyPractice = false);
