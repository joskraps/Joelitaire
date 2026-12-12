using Scalar.AspNetCore;

namespace Joelitaire.Foundations.Web;

internal static class WebDocumentation
{
    internal static void MapWebDocumentation(this WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.MapScalarApiReference();
        }
    }
}
