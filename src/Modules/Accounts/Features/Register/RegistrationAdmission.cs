using Joelitaire.Foundations.Web;

namespace Joelitaire.Modules.Accounts;

internal sealed class RegistrationAdmission : IDisposable
{
    private readonly SlidingWindowAdmission limiter;

    public RegistrationAdmission(IConfiguration configuration)
    {
        var permits = configuration.GetValue("AbuseProtection:RegistrationPermitLimit", 5);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(permits);
        limiter = new(permits, TimeSpan.FromMinutes(10), segments: 10);
    }

    internal IResult? CheckRegistration(HttpContext context) =>
        limiter.Check(context, WebRateLimits.AddressKey(context.Connection.RemoteIpAddress, useNetwork: true));

    public void Dispose() => limiter.Dispose();
}
