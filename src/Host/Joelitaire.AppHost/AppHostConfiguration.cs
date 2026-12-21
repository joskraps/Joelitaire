using Microsoft.Extensions.DependencyInjection;

internal static class AppHostConfiguration
{
    internal static void Configure(IDistributedApplicationBuilder builder, string tlsDirectory)
    {
        var certificate = Path.Combine(tlsDirectory, "joelitaire.pem");
        var privateKey = Path.Combine(tlsDirectory, "joelitaire-key.pem");
        if (builder.ExecutionContext.IsRunMode && (!File.Exists(certificate) || !File.Exists(privateKey)))
            throw new InvalidOperationException("Run scripts/setup-local-https.ps1 before starting the app locally.");

        var browserTests = bool.TryParse(builder.Configuration["BrowserTests:Enabled"], out var enabled) && enabled;
        var passwordRecoveryTests = browserTests &&
            bool.TryParse(builder.Configuration["BrowserTests:PasswordRecovery"], out var recovery) && recovery;
        var volume = builder.Configuration["Storage:SqlVolume"] ?? "joelitaire-sql-data";
        var sql = builder.AddSqlServer("sql");
        if (!browserTests)
            sql.WithDataVolume(volume);
        var database = sql.AddDatabase("joelitaire");
        var cache = builder.AddRedis("cache");

        var mail = builder.AddContainer("mail", "axllent/mailpit", "v1.27.8")
            .WithEndpoint(name: "smtp", targetPort: 1025)
            .WithHttpEndpoint(name: "inbox", targetPort: 8025, port: passwordRecoveryTests ? 18026 : null);

        var migrator = builder.AddProject<Projects.Joelitaire_DbMigrator>("db-migrator")
            .WithReference(database)
            .WaitFor(database)
            .WithArgs("apply");

        var api = browserTests
            ? builder.AddProject<Projects.Joelitaire_Api>("api", launchProfileName: null).WithHttpsEndpoint()
            : builder.AddProject<Projects.Joelitaire_Api>("api");
        api
            .WithEnvironment("GameModes__RankedRace", browserTests ? "true" : builder.Configuration["GameModes:RankedRace"] ?? "false")
            .WithEnvironment("GameModes__PrivateCoop", browserTests ? "true" : builder.Configuration["GameModes:PrivateCoop"] ?? "false")
            .WithEnvironment("GameModes__SharedBoardCompetition", browserTests ? "true" : builder.Configuration["GameModes:SharedBoardCompetition"] ?? "false")
            .WithEnvironment("GameModes__DailySolo", browserTests ? "true" : builder.Configuration["GameModes:DailySolo"] ?? "false")
            .WithEnvironment("GameModes__WeeklySolo", browserTests ? "true" : builder.Configuration["GameModes:WeeklySolo"] ?? "false")
            .WithEnvironment("GameModes__SameDealRace", browserTests ? "true" : builder.Configuration["GameModes:SameDealRace"] ?? "false")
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

        if (builder.Configuration["DatabaseOptions:MigrationsAssembly"] is { Length: > 0 } migrationsAssembly)
        {
            migrator.WithEnvironment("DatabaseOptions__MigrationsAssembly", migrationsAssembly);
            api.WithEnvironment("DatabaseOptions__MigrationsAssembly", migrationsAssembly);
        }

        if (browserTests)
        {
            api.WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
                .WithEnvironment("GameModes__Solo", "true")
                .WithEnvironment("AbuseProtection__RegistrationPermitLimit", "100")
                .WithEnvironment("Accounts__EmailConfirmation__Origin", passwordRecoveryTests ? "https://localhost:5175" : "");
        }

        if (builder.ExecutionContext.IsRunMode &&
            (browserTests || (bool.TryParse(builder.Configuration["GameModes:SameDealRace"], out var racePreview) && racePreview)))
        {
            api.WithEnvironment("RaceLobbyPreview", "true");
        }

        if (!browserTests && builder.ExecutionContext.IsRunMode && builder.Configuration["Accounts:EmailConfirmation:Origin"] is { Length: > 0 } confirmationOrigin)
            api.WithEnvironment("Accounts__EmailConfirmation__Origin", confirmationOrigin);

        if (!browserTests)
            builder.AddLocalMetrics(api);

        var webPort = browserTests ? 5175 : 5174;
        builder.AddJavaScriptApp("web", "../../web")
            .WithHttpsEndpoint(port: webPort, targetPort: webPort, isProxied: false)
            .WithEnvironment("JOELITAIRE_WEB_PORT", webPort.ToString(System.Globalization.CultureInfo.InvariantCulture))
            .WithReference(api)
            .WithEnvironment("API_PROXY_TARGET", api.GetEndpoint("https"))
            .WithEnvironment("JOELITAIRE_TLS_CERT", certificate)
            .WithEnvironment("JOELITAIRE_TLS_KEY", privateKey)
            .WaitFor(api);

        if (!browserTests && builder.ExecutionContext.IsRunMode)
        {
            var sharePort443 = OperatingSystem.IsWindows() && File.Exists(Path.Combine(tlsDirectory, "httpsys.enabled"));
            builder.Services.AddSingleton(new LocalFrontendProxyOptions(certificate, privateKey, sharePort443));
            builder.Services.AddHostedService<LocalFrontendProxy>();
        }
    }
}
