namespace Joelitaire.Modules.Solo;

public sealed record ChallengeProgress(string Name, string Rule, int Progress, int Goal, bool AllowRecycle);
