using System.Net.Mail;

namespace Joelitaire.Modules.Accounts;

internal static class EmailAddress
{
    internal static bool TryRead(string? raw, out string address)
    {
        address = raw?.Trim() ?? "";
        return address.Length is > 0 and <= 256 && MailAddress.TryCreate(address, out var parsed) &&
            string.Equals(parsed.Address, address, StringComparison.Ordinal) &&
            !address.Any(char.IsControl);
    }
}
