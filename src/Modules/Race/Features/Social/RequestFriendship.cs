using Mediator;

namespace Joelitaire.Modules.Race;

public sealed record RequestFriendship(string Owner, string Friend) : ICommand<SocialOutcome>;
