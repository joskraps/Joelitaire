using System.Security.Claims;
using FluentValidation;
using Joelitaire.Foundations.Security;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Joelitaire.Modules.Solo;

internal static class CreateGameEndpoint
{
    internal static async ValueTask<Results<Created<SoloView>, BadRequest<string>>> HandleAsync(
        CreateGameOptions? options, ClaimsPrincipal player, IMediator mediator, CancellationToken cancellation)
    {
        try
        {
            var command = new CreateGameCommand(PlayerSession.UserId(player), options?.DrawCount ?? 1, options?.TimerMinutes);
            var view = await mediator.Send(command, cancellation).ConfigureAwait(false);
            return TypedResults.Created($"/api/solo/{view.Id}", view);
        }
        catch (ValidationException failure)
        {
            return TypedResults.BadRequest(failure.Errors.First().ErrorMessage);
        }
    }
}
