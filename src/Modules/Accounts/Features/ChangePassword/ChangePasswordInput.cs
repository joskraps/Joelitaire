namespace Joelitaire.Modules.Accounts;

internal sealed record ChangePasswordInput(string? CurrentPassword, string? NewPassword);
