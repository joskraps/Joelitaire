using Mediator;

namespace Joelitaire.Modules.Accounts;

public sealed record ResetPassword(string? User, string? Token, string? NewPassword) : ICommand<bool>;
