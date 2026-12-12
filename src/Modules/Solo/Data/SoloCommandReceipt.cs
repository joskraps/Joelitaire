namespace Joelitaire.Modules.Solo;

internal sealed class SoloCommandReceipt
{
    public Guid GameId { get; init; }
    public Guid CommandId { get; init; }
    public required string Request { get; init; }
    public required string Response { get; init; }
}
