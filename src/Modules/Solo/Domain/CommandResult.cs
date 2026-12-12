namespace Joelitaire.Modules.Solo;

internal sealed record CommandResult(SoloView? View, string? Error = null);
