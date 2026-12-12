namespace Joelitaire.Foundations.Caching;

public sealed class CacheOptions
{
    public string? Prefix { get; init; }
    public bool? UseTls { get; init; }
    public TimeSpan Expiration { get; init; } = TimeSpan.FromMinutes(10);
    public TimeSpan LocalExpiration { get; init; } = TimeSpan.FromSeconds(30);
    public int MaximumKeyLength { get; init; } = 1024;
    public long MaximumPayloadBytes { get; init; } = 1024 * 1024;
}
