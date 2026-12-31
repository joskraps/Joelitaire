using Joelitaire.Foundations.Caching;
using Joelitaire.Foundations.Eventing;
using Joelitaire.Foundations.Jobs;
using Joelitaire.Foundations.Mailing;
using Joelitaire.Foundations.Persistence;
using Joelitaire.Foundations.Security;
using Joelitaire.Foundations.Web;
using Joelitaire.Modules.Accounts;
using Joelitaire.Modules.Gameplay;
using Joelitaire.Modules.Profile;
using Joelitaire.Modules.Solo;
using Joelitaire.Modules.Race;
using Joelitaire.Modules.Status;

var builder = WebApplication.CreateBuilder(args);
LocalConfiguration.AddLocalSettings(builder.Configuration);
builder.Services.AddMediator(options =>
{
    options.ServiceLifetime = ServiceLifetime.Scoped;
    options.Assemblies = [typeof(AccountsModule), typeof(StatusModule), typeof(ProfileModule), typeof(SoloModule), typeof(RaceModule)];
});
builder.AddJoelitaireWeb(GameMetricViews.Configure);
builder.Services.AddOptions<GameModeOptions>().Bind(builder.Configuration.GetSection("GameModes"));
builder.Services.AddSingleton<IGameModeAvailability, GameModeAvailability>();
builder.Services.AddJoelitairePersistence(builder.Configuration);
builder.Services.AddJoelitaireCache(builder.Configuration, builder.Environment.EnvironmentName);
builder.Services.AddJoelitaireEventing(builder.Configuration);
builder.Services.AddJoelitaireJobs(builder.Configuration);
builder.Services.AddJoelitaireMail(builder.Configuration);
builder.AddApiHealthChecks();
PlayerSecurity.AddSecurity(builder);
builder.AddJoelitaireModules(new AccountsModule(), new SoloModule(), new RaceModule(), new ProfileModule(), new StatusModule());

var app = builder.Build();
app.UseJoelitaireWeb(AccountsModule.UseAccountOperationAdmission);
app.MapGameModes();

app.MapJoelitaireModules();
app.MapJoelitaireJobs();
app.Run();
