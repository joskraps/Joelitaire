using System.Globalization;
using Microsoft.AspNetCore.Localization;

namespace Joelitaire.Foundations.Web;

internal static class WebLocalization
{
    internal static void AddWebLocalization(this WebApplicationBuilder builder)
    {
        builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
        builder.Services.Configure<RequestLocalizationOptions>(options =>
        {
            var names = builder.Configuration.GetSection("Web:Cultures").Get<string[]>() ?? ["en-US"];
            var cultures = names.Select(CultureInfo.GetCultureInfo).ToArray();
            options.DefaultRequestCulture = new RequestCulture(cultures.First());
            options.SupportedCultures = cultures;
            options.SupportedUICultures = cultures;
            options.ApplyCurrentCultureToResponseHeaders = true;
        });
    }
}
