using System.Security.Cryptography;
using System.Text;

namespace Joelitaire.Modules.Race;

internal sealed class Friendship
{
    public required string Id { get; init; }
    public required string SenderId { get; init; }
    public required string RecipientId { get; init; }
    public bool Accepted { get; set; }

    internal static string Key(string owner, string friend)
    {
        var pair = new[] { owner, friend }.Order(StringComparer.Ordinal);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("|", pair))));
    }
}
