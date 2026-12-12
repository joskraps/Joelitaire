namespace Joelitaire.Foundations.Web;

internal static class WebCors
{
    internal static void AddWebCors(this WebApplicationBuilder builder) =>
        builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
        {
            var origins = builder.Configuration.GetSection("Web:AllowedOrigins").Get<string[]>() ?? [];
            if (origins.Length > 0)
                policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
        }));
}
