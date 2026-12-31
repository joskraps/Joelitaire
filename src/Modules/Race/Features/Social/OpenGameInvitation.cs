using Mediator;

namespace Joelitaire.Modules.Race;

public sealed record OpenGameInvitation(string Owner, Guid Id) : ICommand<SocialOutcome>;
