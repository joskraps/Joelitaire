using System.Globalization;

internal static class AppHostConfiguration
{
    private const int DefaultLocalWebPort = 5174;
    private const int BrowserTestsWebPort = 5175;
    private const int PasswordRecoveryInboxPort = 18026;
    private const string EmailConfirmationOrigin = "Accounts:EmailConfirmation:Origin";
    private static readonly string[] PreviewModes =
        ["RankedRace", "PrivateCoop", "SharedBoardCompetition", "DailySolo", "WeeklySolo", "SameDealRace"];

    internal static void Configure(IDistributedApplicationBuilder builder, string tlsDirectory)
    {
        var certificate = Path.Combine(tlsDirectory, "joelitaire.pem");
        var privateKey = Path.Combine(tlsDirectory, "joelitaire-key.pem");
        if (builder.ExecutionContext.IsRunMode && (!File.Exists(certificate) || !File.Exists(privateKey)))
            throw new InvalidOperationException("Run scripts/setup-local-https.ps1 before starting the app locally.");

        var browserTests = bool.TryParse(builder.Configuration["BrowserTests:Enabled"], out var enabled) && enabled;
        var passwordRecoveryTests = browserTests &&
            bool.TryParse(builder.Configuration["BrowserTests:PasswordRecovery"], out var recovery) && recovery;
        var webPort = browserTests ? BrowserTestsWebPort : ReadLocalWebPort(builder.Configuration["LocalWeb:Port"]);
        var volume = builder.Configuration["Storage:SqlVolume"] ?? "joelitaire-sql-data";
        var sql = builder.AddSqlServer("sql");
        if (!browserTests)
            sql.WithDataVolume(volume);
        var database = sql.AddDatabase("joelitaire");
        var cache = builder.AddRedis("cache");

        var mail = builder.AddContainer("mail", "axllent/mailpit", "v1.27.8")
            .WithEndpoint(name: "smtp", targetPort: 1025)
            .WithHttpEndpoint(name: "inbox", targetPort: 8025, port: passwordRecoveryTests ? PasswordRecoveryInboxPort : null);

        var migrator = builder.AddProject<Projects.Joelitaire_DbMigrator>("db-migrator")
            .WithReference(database)
            .WaitFor(database)
            .WithArgs("apply");

        var api = browserTests
            ? builder.AddProject<Projects.Joelitaire_Api>("api", launchProfileName: null).WithHttpsEndpoint()
            : builder.AddProject<Projects.Joelitaire_Api>("api");
        api
            .WithEnvironment("Kestrel__Certificates__Default__Path", certificate)
            .WithEnvironment("Kestrel__Certificates__Default__KeyPath", privateKey)
            .WithReference(database)
            .WithReference(cache)
            .WithEnvironment("Mail__Host", mail.GetEndpoint("smtp").Property(EndpointProperty.Host))
            .WithEnvironment("Mail__Port", mail.GetEndpoint("smtp").Property(EndpointProperty.Port))
            .WithEnvironment("Mail__UseTls", "false")
            .WaitFor(database)
            .WaitFor(cache)
            .WaitForCompletion(migrator)
            .WithHttpHealthCheck("/health", endpointName: "https");

        ConfigureApiProfile(builder, api, browserTests, passwordRecoveryTests, webPort);

        if (builder.Configuration["DatabaseOptions:MigrationsAssembly"] is { Length: > 0 } migrationsAssembly)
        {
            migrator.WithEnvironment("DatabaseOptions__MigrationsAssembly", migrationsAssembly);
            api.WithEnvironment("DatabaseOptions__MigrationsAssembly", migrationsAssembly);
        }

        if (!browserTests)
            builder.AddLocalMetrics(api);

        builder.AddJavaScriptApp("web", "../../web")
            .WithHttpsEndpoint(port: webPort, targetPort: webPort, isProxied: false)
            .WithEnvironment("JOELITAIRE_WEB_PORT", webPort.ToString(CultureInfo.InvariantCulture))
            .WithReference(api)
            .WithEnvironment("API_PROXY_TARGET", api.GetEndpoint("https"))
            .WithEnvironment("JOELITAIRE_TLS_CERT", certificate)
            .WithEnvironment("JOELITAIRE_TLS_KEY", privateKey)
            .WaitFor(api);
    }

    private static int ReadLocalWebPort(string? value)
    {
        if (value is null)
            return DefaultLocalWebPort;
        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var port) || port is < 1 or > 65535)
            throw new InvalidOperationException("LocalWeb:Port must be an integer between 1 and 65535.");
        return port;
    }

    private static void ConfigureApiProfile(IDistributedApplicationBuilder builder, IResourceBuilder<ProjectResource> api,
        bool browserTests, bool passwordRecoveryTests, int webPort)
    {
        foreach (var mode in PreviewModes)
            api.WithEnvironment($"GameModes__{mode}", browserTests ? "true" : builder.Configuration[$"GameModes:{mode}"] ?? "false");

        var confirmationKey = EmailConfirmationOrigin.Replace(":", "__", StringComparison.Ordinal);
        if (browserTests)
        {
            api.WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
                .WithEnvironment("GameModes__Solo", "true")
                .WithEnvironment("AbuseProtection__RegistrationPermitLimit", "100")
                .WithEnvironment(confirmationKey, passwordRecoveryTests ? $"https://localhost:{webPort}" : "");
        }
        else if (builder.ExecutionContext.IsRunMode && builder.Configuration[EmailConfirmationOrigin] is { Length: > 0 } confirmationOrigin)
        {
            api.WithEnvironment(confirmationKey, confirmationOrigin);
        }

        if (builder.ExecutionContext.IsRunMode &&
            (browserTests || (bool.TryParse(builder.Configuration["GameModes:SameDealRace"], out var racePreview) && racePreview)))
        {
            api.WithEnvironment("RaceLobbyPreview", "true");
        }
    }
}
