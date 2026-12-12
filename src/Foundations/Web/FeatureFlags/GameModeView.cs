namespace Joelitaire.Foundations.Web;

public sealed record GameModeView(bool Enabled, bool Released)
{
    public bool Playable => Enabled && Released;
}
