namespace Joelitaire.Modules.Race;

internal sealed class SocialPresence
{
    public required string PlayerId { get; init; }
    public DateTimeOffset LastSeen { get; set; }
}
