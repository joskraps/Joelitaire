using Mediator;

namespace Joelitaire.Modules.Race;

public sealed record RespondToGameInvitation(string Owner, Guid Id, bool Accept) : ICommand<SocialOutcome>;
