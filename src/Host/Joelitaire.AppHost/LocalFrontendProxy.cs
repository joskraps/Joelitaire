using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Yarp.ReverseProxy.Configuration;

internal sealed class LocalFrontendProxy(ILogger<LocalFrontendProxy> logger, LocalFrontendProxyOptions options)
    : IHostedService, IAsyncDisposable
{
    private WebApplication? proxy;

    internal string? Address => proxy?.Urls.SingleOrDefault();

    public async Task StartAsync(CancellationToken cancellation)
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions
        {
            Args = [],
            EnvironmentName = Environments.Development
        });

        if (OperatingSystem.IsWindows() && options.ShareIisPort)
        {
            builder.WebHost.UseHttpSys(server => server.UrlPrefixes.Add("https://joelitaire.localhost:443/"));
        }
        else
        {
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Kestrel:Certificates:Default:Path"] = options.Certificate,
                ["Kestrel:Certificates:Default:KeyPath"] = options.PrivateKey
            });
            builder.WebHost.UseKestrelHttpsConfiguration().UseUrls(options.ListenUrl);
        }

        builder.Services.AddReverseProxy().LoadFromMemory(
            [
                new RouteConfig
                {
                    RouteId = "joelitaire",
                    ClusterId = "frontend",
                    Match = new RouteMatch { Hosts = ["joelitaire.localhost"], Path = "/{**path}" },
                    Transforms = [new Dictionary<string, string> { ["RequestHeaderOriginalHost"] = "true" }]
                }
            ],
            [
                new ClusterConfig
                {
                    ClusterId = "frontend",
                    Destinations = new Dictionary<string, DestinationConfig>
                    {
                        ["vite"] = new() { Address = options.Destination }
                    }
                }
            ]);

        proxy = builder.Build();
        proxy.Use(async (context, next) =>
        {
            var address = context.Connection.RemoteIpAddress;
            if (address is null || !IPAddress.IsLoopback(address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }

            await next(context);
        });
        proxy.MapReverseProxy();

        try
        {
            await proxy.StartAsync(cancellation);
        }
        catch (Exception error) when (!cancellation.IsCancellationRequested &&
            (error is IOException or System.ComponentModel.Win32Exception))
        {
            logger.LogWarning(error, "Could not start https://joelitaire.localhost. " +
                "The direct frontend is https://localhost:5174. If IIS owns port 443, run scripts/enable-httpsys-proxy.ps1 as administrator.");
            await proxy.DisposeAsync();
            proxy = null;
        }
    }

    public Task StopAsync(CancellationToken cancellation) =>
        proxy?.StopAsync(cancellation) ?? Task.CompletedTask;

    public ValueTask DisposeAsync() => proxy?.DisposeAsync() ?? ValueTask.CompletedTask;
}
