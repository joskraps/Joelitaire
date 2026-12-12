using Joelitaire.Foundations.Eventing.Abstractions;

namespace Joelitaire.Modules.Solo;

public sealed record SoloCompleted(Guid Id, string PlayerId, Guid GameId, string Outcome) : IIntegrationEvent;
