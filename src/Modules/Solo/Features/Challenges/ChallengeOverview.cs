namespace Joelitaire.Modules.Solo;

internal sealed record ChallengeOverview(DateTimeOffset Day, DateTimeOffset ResetsAt, string Name, string Rule,
    int DrawCount, Guid? ActiveGameId, bool Cleared);
