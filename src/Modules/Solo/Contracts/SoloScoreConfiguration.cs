namespace Joelitaire.Modules.Solo;

public sealed record SoloScoreConfiguration(int DrawCount, bool Timed, int? TimerMinutes, SoloHistoryEntry[] Scores);
