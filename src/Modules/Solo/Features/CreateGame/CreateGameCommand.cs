using Mediator;

namespace Joelitaire.Modules.Solo;

public sealed record CreateGameCommand(string Owner, int DrawCount, int? TimerMinutes) : ICommand<SoloView>;
