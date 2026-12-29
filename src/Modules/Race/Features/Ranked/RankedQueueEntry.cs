namespace Joelitaire.Modules.Race;

internal sealed class RankedQueueEntry
{
    public long Position { get; init; }
    public required string PlayerId { get; init; }
    public DateTimeOffset? JoinedAt { get; init; }
    public Guid? OfferId { get; set; }
    public DateTimeOffset? ReadyUntil { get; set; }
    public bool Accepted { get; set; }
    public DateTimeOffset? CooldownUntil { get; private set; }

    internal void Requeue()
    {
        OfferId = null;
        ReadyUntil = null;
        Accepted = false;
        CooldownUntil = null;
    }

    internal void Cooldown(DateTimeOffset now)
    {
        Requeue();
        CooldownUntil = now.AddSeconds(60);
    }
}
