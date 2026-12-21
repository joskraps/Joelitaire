using Mediator;

namespace Joelitaire.Modules.Accounts;

public sealed record DeleteAccount(string Player, string? Confirmation, string? Password, bool RecentSignIn)
    : ICommand<DeleteAccountResult>;
