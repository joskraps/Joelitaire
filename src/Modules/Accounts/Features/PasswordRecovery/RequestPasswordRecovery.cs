using Mediator;

namespace Joelitaire.Modules.Accounts;

public sealed record RequestPasswordRecovery(string Username, Uri Origin) : ICommand<Unit>;
