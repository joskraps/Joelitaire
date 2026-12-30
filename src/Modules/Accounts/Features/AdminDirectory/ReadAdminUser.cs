using Mediator;

namespace Joelitaire.Modules.Accounts;

public sealed record ReadAdminUser(string Id) : IQuery<AdminUserDetail?>;

public sealed record AdminUserDetail(string Id, string Username, string? Email, bool EmailConfirmed, string[] Providers);
