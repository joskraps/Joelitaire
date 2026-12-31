using Mediator;

namespace Joelitaire.Modules.Race;

public sealed record SendGameInvitation(string Owner, string Friend, string Mode) : ICommand<SocialOutcome>;
