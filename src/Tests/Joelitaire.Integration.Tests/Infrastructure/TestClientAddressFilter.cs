using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;

namespace Joelitaire.Integration.Tests;

internal sealed class TestClientAddressFilter : IStartupFilter
{
    private const string Header = "X-Test-Client-Address";
    private static int nextAddress;

    internal static void Assign(HttpClient client) =>
        client.DefaultRequestHeaders.Add(Header, $"2001:db8:{Interlocked.Increment(ref nextAddress):x}::1");

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use((context, proceed) =>
        {
            if (IPAddress.TryParse(context.Request.Headers[Header], out var address))
                context.Connection.RemoteIpAddress = address;
            return proceed(context);
        });
        next(app);
    };
}
