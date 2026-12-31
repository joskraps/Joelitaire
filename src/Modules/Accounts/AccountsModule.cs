using Joelitaire.Foundations.Persistence;
using Joelitaire.Foundations.Web;
using Microsoft.AspNetCore.Identity;

namespace Joelitaire.Modules.Accounts;

public sealed class AccountsModule : IWebModule
{
    public void Add(WebApplicationBuilder builder)
    {
        builder.Services.AddScoped<PlayerDirectoryReader>();
        builder.Services.AddAccountRateLimits();
        AddPersistence(builder.Services, builder.Configuration);
        builder.AddGoogleLogin();
        builder.AddAmazonLogin();
        builder.AddAppleLogin();
        builder.Services.AddDataProtection();
        builder.Services.AddAccountSessionValidation();
        builder.Services.AddAdminAuthorization();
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
        }).AddRoles<IdentityRole>().AddEntityFrameworkStores<AccountDb>().AddSignInManager().AddDefaultTokenProviders();
    }

    public static void UseAccountOperationAdmission(WebApplication app) =>
        app.UseMiddleware<AccountOperationMiddleware>();

    public void Map(WebApplication app)
    {
        app.UseMiddleware<AccountSessionConnectionsMiddleware>();
        app.UseMiddleware<ConfirmedEmailMiddleware>();
        app.MapAccounts();
        app.MapAdminDirectory();
    }

    public static void AddPersistence(IServiceCollection services, IConfiguration configuration) =>
        services.AddJoelitaireSql<AccountDb>(configuration);
}
