using Joelitaire.Foundations.Caching;
using Joelitaire.Foundations.Eventing;
using Joelitaire.Foundations.Jobs;
using Joelitaire.Foundations.Mailing;
using Joelitaire.Foundations.Persistence;
using Joelitaire.Foundations.Security;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Joelitaire.Foundations.Web;
using Joelitaire.Modules.Accounts;
using Joelitaire.Modules.Profile;
using Joelitaire.Modules.Solo;
using Joelitaire.Modules.Race;
using Joelitaire.Modules.Status;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddMediator(options =>
{
    options.ServiceLifetime = ServiceLifetime.Scoped;
    options.Assemblies = [typeof(AccountsModule), typeof(StatusModule), typeof(ProfileModule), typeof(SoloModule), typeof(RaceModule)];
});
builder.AddJoelitaireWeb();
builder.Services.AddJoelitairePersistence(builder.Configuration);
builder.Services.AddJoelitaireCache(builder.Configuration, builder.Environment.EnvironmentName);
builder.Services.AddJoelitaireEventing(builder.Configuration);
builder.Services.AddJoelitaireJobs(builder.Configuration);
builder.Services.AddJoelitaireMail(builder.Configuration);
builder.Services.AddHealthChecks().AddCheck<DatabaseMigrationsHealthCheck>("database-migrations")
    .AddAsyncCheck("sql", async cancellation =>
{
    await using var connection = new SqlConnection(builder.Configuration.GetConnectionString("joelitaire"));
    await connection.OpenAsync(cancellation);
    return HealthCheckResult.Healthy();
});
PlayerSecurity.AddSecurity(builder);
builder.AddJoelitaireModules(new AccountsModule(), new SoloModule(), new RaceModule(), new ProfileModule(), new StatusModule());

var app = builder.Build();
app.UseJoelitaireWeb();

app.MapJoelitaireModules();
app.MapJoelitaireJobs();
app.Run();
