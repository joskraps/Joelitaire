using FluentValidation;

namespace Joelitaire.Foundations.Web;

public static class WebModules
{
    public static void AddJoelitaireModules(this WebApplicationBuilder builder, params IWebModule[] modules)
    {
        builder.Services.AddValidatorsFromAssemblies(modules.Select(module => module.GetType().Assembly).Distinct());
        foreach (var module in modules)
        {
            module.Add(builder);
            builder.Services.AddSingleton(module);
        }
    }

    public static void MapJoelitaireModules(this WebApplication app)
    {
        foreach (var module in app.Services.GetServices<IWebModule>())
            module.Map(app);
    }
}
