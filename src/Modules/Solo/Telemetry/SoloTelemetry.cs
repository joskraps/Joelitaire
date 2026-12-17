using Joelitaire.Modules.Gameplay;

namespace Joelitaire.Modules.Solo;

internal static class SoloTelemetry
{
    internal static string Mode(bool weekly, bool daily, bool challenge = false) =>
        challenge ? "solo_challenge" : daily ? "daily_solo" : weekly ? "weekly_solo" : "solo";

    internal static void RecordSettlement(SoloRecord row, TimeProvider time)
    {
        if (row.CompletedAt is { } terminal)
        {
            var outcome = row.TimedOut ? "timeout" : row.Outcome switch
            {
                "won" => "completed",
                "lost" => "conceded",
                _ => row.Outcome,
            };
            GameTelemetry.Settled(Mode(row.RankedPeriodStart is not null, row.IsDaily, row.ChallengeDay is not null),
                outcome, terminal, time.GetUtcNow());
        }
    }
}
