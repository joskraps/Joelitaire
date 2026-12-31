using Mediator;

namespace Joelitaire.Modules.Race;

public sealed record RecordSocialPresence(string Owner) : ICommand<SocialOutcome>;
