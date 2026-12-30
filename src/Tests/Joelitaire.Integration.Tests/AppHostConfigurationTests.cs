extern alias AppHost;

using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Joelitaire.Integration.Tests;

public sealed class AppHostConfigurationTests
{
    [Fact]
    public void Local_resources_wait_for_database_migration_and_expose_observability_endpoints()
    {
        using var files = new TemporaryCertificates();
        var builder = NewBuilder();
        builder.Configuration["DatabaseOptions:MigrationsAssembly"] = "Joelitaire.Migrations.SqlServer";
        builder.Configuration["Accounts:EmailConfirmation:Origin"] = "https://localhost:5174";
        builder.Configuration["GameModes:SameDealRace"] = "true";
        AppHostConfiguration.Configure(builder, files.DirectoryPath);

        var resources = builder.Resources.ToDictionary(resource => resource.Name);
        var apiWait = Assert.Single(resources["api"].Annotations.OfType<WaitAnnotation>(),
            dependency => dependency.Resource.Name == "db-migrator");
        Assert.Equal(WaitType.WaitForCompletion, apiWait.WaitType);
        Assert.Equal(0, apiWait.ExitCode);
        Assert.Contains(resources["db-migrator"].Annotations.OfType<WaitAnnotation>(),
            dependency => dependency.Resource.Name == "joelitaire");
        Assert.Contains(resources["web"].Annotations.OfType<WaitAnnotation>(),
            dependency => dependency.Resource.Name == "api");
        Assert.Contains(resources["web"].Annotations.OfType<EndpointAnnotation>(), endpoint => endpoint.Port == 5174 && endpoint.TargetPort == 5174 && !endpoint.IsProxied);
        Assert.Contains(resources["prometheus"].Annotations.OfType<EndpointAnnotation>(), endpoint => endpoint.Port == 19090);
        Assert.Contains(resources["grafana"].Annotations.OfType<EndpointAnnotation>(), endpoint => endpoint.Port == 13000);
    }

    [Fact]
    public void Password_recovery_browser_profile_exposes_an_isolated_mail_inbox()
    {
        using var files = new TemporaryCertificates();
        var builder = NewBuilder();
        builder.Configuration["BrowserTests:Enabled"] = "true";
        builder.Configuration["BrowserTests:PasswordRecovery"] = "true";
        builder.Configuration["LocalWeb:Port"] = "5274";
        AppHostConfiguration.Configure(builder, files.DirectoryPath);

        var mail = builder.Resources.Single(resource => resource.Name == "mail");
        Assert.Contains(mail.Annotations.OfType<EndpointAnnotation>(), endpoint => endpoint.Name == "inbox" && endpoint.Port == 18026);
        var web = builder.Resources.Single(resource => resource.Name == "web");
        Assert.Contains(web.Annotations.OfType<EndpointAnnotation>(), endpoint => endpoint.Port == 5175 && endpoint.TargetPort == 5175);
    }

    [Fact]
    public void Local_web_port_override_changes_the_listening_port()
    {
        using var files = new TemporaryCertificates();
        var builder = NewBuilder();
        builder.Configuration["LocalWeb:Port"] = "5274";
        AppHostConfiguration.Configure(builder, files.DirectoryPath);
        var web = builder.Resources.Single(resource => resource.Name == "web");
        Assert.Contains(web.Annotations.OfType<EndpointAnnotation>(), endpoint => endpoint.Port == 5274 && endpoint.TargetPort == 5274);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("65536")]
    [InlineData("invalid")]
    public void Local_web_port_must_be_valid(string port)
    {
        using var files = new TemporaryCertificates();
        var builder = NewBuilder();
        builder.Configuration["LocalWeb:Port"] = port;
        var failure = Assert.Throws<InvalidOperationException>(() => AppHostConfiguration.Configure(builder, files.DirectoryPath));
        Assert.Contains("LocalWeb:Port", failure.Message);
    }

    [Theory]
    [InlineData("BrowserTests:Enabled")]
    [InlineData("BrowserTests:PasswordRecovery")]
    [InlineData("GameModes:SameDealRace")]
    [InlineData("GameModes:WeeklySolo")]
    public void Malformed_flags_fail_before_resources_are_added(string key)
    {
        using var files = new TemporaryCertificates();
        var builder = NewBuilder();
        builder.Configuration[key] = "invalid";
        var failure = Assert.Throws<InvalidOperationException>(() => AppHostConfiguration.Configure(builder, files.DirectoryPath));
        Assert.Contains(key, failure.Message);
        Assert.DoesNotContain(builder.Resources, resource => resource.Name == "api");
    }

    [Fact]
    public void Local_start_requires_a_certificate_and_key()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var failure = Assert.Throws<InvalidOperationException>(() => AppHostConfiguration.Configure(NewBuilder(), path));
        Assert.Contains("setup-local-https.ps1", failure.Message);
    }

    [Fact]
    public void Local_observability_ports_can_be_overridden()
    {
        using var files = new TemporaryCertificates();
        var builder = NewBuilder();
        builder.Configuration["LocalMetrics:Prometheus:Port"] = "29090";
        builder.Configuration["LocalMetrics:Grafana:Port"] = "23000";

        AppHostConfiguration.Configure(builder, files.DirectoryPath);

        var resources = builder.Resources.ToDictionary(resource => resource.Name);
        Assert.Contains(resources["prometheus"].Annotations.OfType<EndpointAnnotation>(),
            endpoint => endpoint.Port == 29090 && endpoint.TargetPort == 9090);
        Assert.Contains(resources["grafana"].Annotations.OfType<EndpointAnnotation>(),
            endpoint => endpoint.Port == 23000 && endpoint.TargetPort == 3000);
    }

    [Fact]
    public void Local_settings_override_json_and_environment_overrides_local_settings()
    {
        using var files = new TemporaryCertificates();
        File.WriteAllText(Path.Combine(files.DirectoryPath, "appsettings.json"), """{"LocalWeb":{"Port":5174}}""");
        File.WriteAllText(Path.Combine(files.DirectoryPath, "appsettings.Development.json"), """{"LocalWeb":{"Port":5274}}""");
        File.WriteAllText(Path.Combine(files.DirectoryPath, "appsettings.Local.json"), """{"LocalWeb":{"Port":5374}}""");

        using var configuration = new ConfigurationManager();
        configuration.SetBasePath(files.DirectoryPath);
        configuration.AddJsonFile("appsettings.json");
        configuration.AddJsonFile("appsettings.Development.json");
        var prefix = $"TEST_{Guid.NewGuid():N}_";
        var variable = prefix + "LocalWeb__Port";
        Environment.SetEnvironmentVariable(variable, "5474");
        try
        {
            configuration.AddEnvironmentVariables(prefix);
            AppHost::LocalConfiguration.AddLocalSettings(configuration);
            Assert.Equal("5474", configuration["LocalWeb:Port"]);
            configuration.Sources.RemoveAt(configuration.Sources.Count - 1);
            Assert.Equal("5374", configuration["LocalWeb:Port"]);
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, null);
            File.Delete(Path.Combine(files.DirectoryPath, "appsettings.json"));
            File.Delete(Path.Combine(files.DirectoryPath, "appsettings.Development.json"));
            File.Delete(Path.Combine(files.DirectoryPath, "appsettings.Local.json"));
        }
    }

    private static IDistributedApplicationBuilder NewBuilder() =>
        DistributedApplication.CreateBuilder(new DistributedApplicationOptions
        {
            AssemblyName = typeof(AppHostConfiguration).Assembly.FullName,
            DisableDashboard = true,
            Args = [],
        });

    private sealed class TemporaryCertificates : IDisposable
    {
        internal string DirectoryPath { get; } = Directory.CreateTempSubdirectory("joelitaire-apphost-").FullName;

        internal TemporaryCertificates()
        {
            File.WriteAllText(Path.Combine(DirectoryPath, "joelitaire.pem"), "builder-only certificate");
            File.WriteAllText(Path.Combine(DirectoryPath, "joelitaire-key.pem"), "builder-only key");
        }

        public void Dispose()
        {
            File.Delete(Path.Combine(DirectoryPath, "joelitaire.pem"));
            File.Delete(Path.Combine(DirectoryPath, "joelitaire-key.pem"));
            Directory.Delete(DirectoryPath);
        }
    }
}
