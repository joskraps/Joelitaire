namespace Joelitaire.Foundations.Mailing;

public sealed class MailOptions
{
    public string Host { get; init; } = "localhost";
    public int Port { get; init; } = 1025;
    public string From { get; init; } = "joelitaire@localhost";
    public string? Username { get; init; }
    public string? Password { get; init; }
    public bool UseTls { get; init; } = true;
}
