using System.Security.Claims;
using Joelitaire.Foundations.Security;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Solo;

internal static class ReadGameEndpoint
{
    internal static Task<Results<Ok<SoloView>, NotFound>> HandleAsync(
        Guid id, ClaimsPrincipal player, SoloDb database, TimeProvider time, CancellationToken cancellation) =>
        HandleInModeAsync(id, player, database, time, cancellation, weekly: false);

    internal static async Task<Results<Ok<SoloView>, NotFound>> HandleInModeAsync(
        Guid id, ClaimsPrincipal player, SoloDb database, TimeProvider time, CancellationToken cancellation, bool weekly,
        bool daily = false, bool challenge = false)
    {
        var owner = PlayerSession.UserId(player);
        var row = await database.Games.AsNoTracking().InMode(weekly, daily, challenge)
            .SingleOrDefaultAsync(game => game.Id == id && game.OwnerId == owner, cancellation);
        if (row is null)
            return TypedResults.NotFound();

        var now = time.GetUtcNow();
        var game = row.Restore();
        game.Expire(now);

        return TypedResults.Ok(game.Read(now));
    }
}
