using Mediator;

namespace Joelitaire.Modules.Solo;

public sealed record StartWeeklyRun(string Owner) : ICommand<WeeklyRunStart>;
public sealed record WeeklyRunStart(Guid? GameId, bool IsDaily = false);
