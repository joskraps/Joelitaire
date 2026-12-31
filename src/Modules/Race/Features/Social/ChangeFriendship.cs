using Mediator;

namespace Joelitaire.Modules.Race;

public sealed record ChangeFriendship(string Owner, string Friend, bool Accept) : ICommand<SocialOutcome>;
