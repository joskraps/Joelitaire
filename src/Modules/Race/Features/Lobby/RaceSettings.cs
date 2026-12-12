namespace Joelitaire.Modules.Race;

internal sealed record RaceSettings(int DrawCount, int? CountdownMinutes, bool GuaranteedSolvable)
{
    public bool IsValid() => DrawCount is 1 or 3 && CountdownMinutes is null or (>= 1 and <= 30);
}
