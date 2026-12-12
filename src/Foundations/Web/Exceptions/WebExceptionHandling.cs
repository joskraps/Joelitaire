using Joelitaire.Foundations.Core;

namespace Joelitaire.Foundations.Web;

internal static class WebExceptionHandling
{
    internal static void UseWebExceptions(this WebApplication app) =>
        app.UseExceptionHandler(new ExceptionHandlerOptions { StatusCodeSelector = Status });

    private static int Status(Exception error) => error switch
    {
        BadHttpRequestException request => request.StatusCode,
        NotFoundException => StatusCodes.Status404NotFound,
        ForbiddenException => StatusCodes.Status403Forbidden,
        UnauthorizedException => StatusCodes.Status401Unauthorized,
        FluentValidation.ValidationException => StatusCodes.Status400BadRequest,
        _ => StatusCodes.Status500InternalServerError
    };
}
