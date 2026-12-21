using Joelitaire.Foundations.Persistence;
using Joelitaire.Foundations.Web;
using Microsoft.AspNetCore.Identity;

namespace Joelitaire.Modules.Accounts;

public sealed class AccountsModule : IWebModule
{
    public void Add(WebApplicationBuilder builder)
    {
        AddPersistence(builder.Services, builder.Configuration);
        builder.AddGoogleLogin();
        builder.Services.AddDataProtection();
        builder.Services.AddAccountSessionValidation();
        builder.Services.AddSingleton<AccountSessionConnections>();
        builder.Services.AddSingleton(EmailConfirmationSettings.Read(builder.Configuration));
        builder.Services.AddScoped<EmailConfirmationSender>();
        builder.Services.AddIdentityCore<IdentityUser>(options =>
        {
            options.Password.RequiredLength = 12;
            options.Password.RequireDigit = false;
            options.Password.RequireLowercase = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireNonAlphanumeric = false;
            options.Lockout.AllowedForNewUsers = true;
        }).AddEntityFrameworkStores<AccountDb>().AddSignInManager().AddDefaultTokenProviders();
    }

    public void Map(WebApplication app)
    {
        foreach (var provider in new[] { "Apple", "Amazon" })
        {
            if (app.Configuration.GetValue<bool>($"Authentication:{provider}:Enabled"))
                app.Logger.LogWarning("{Provider} sign-in was enabled in configuration but its integration is unavailable.", provider);
        }

        app.UseMiddleware<AccountSessionConnectionsMiddleware>();
        app.UseMiddleware<ConfirmedEmailMiddleware>();
        app.MapAccounts();
    }

    public static void AddPersistence(IServiceCollection services, IConfiguration configuration) =>
        services.AddJoelitaireSql<AccountDb>(configuration);
}
