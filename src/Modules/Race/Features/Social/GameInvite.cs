namespace Joelitaire.Modules.Race;

internal sealed class GameInvite
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string SenderId { get; init; }
    public required string RecipientId { get; init; }
    public required string Mode { get; init; }
    public required DateTimeOffset ExpiresAt { get; init; }
    public string Status { get; set; } = "pending";
    public Guid? RoomId { get; set; }
    public bool SenderSeen { get; set; }
}
