namespace Joelitaire.Modules.Race;

internal static class RaceTiming
{
    internal const int StartCountdownSeconds = 3;
    internal const int DisconnectedAfterSeconds = 15;
    internal const int ReconnectGraceSeconds = 60;
    internal const int ForfeitAfterSeconds = DisconnectedAfterSeconds + ReconnectGraceSeconds;
}
