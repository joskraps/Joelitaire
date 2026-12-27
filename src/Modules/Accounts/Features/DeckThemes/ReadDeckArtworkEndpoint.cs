using Joelitaire.Foundations.Security;
using Mediator;
using Microsoft.AspNetCore.Routing;

namespace Joelitaire.Modules.Accounts;

internal static class ReadDeckArtworkEndpoint
{
    private static readonly HashSet<string> DeckIds =
    [
        "gilded-hour", "moss-and-moon", "signal-city", "dust-meridian", "midnight-seance",
        "pelagic-atlas", "orbit-59", "petal-parade", "dojo-dawn", "concrete-rules",
        "circuit-sovereigns", "amber-caravan", "briar-court", "copper-foundry", "frostbound",
        "ink-and-lantern", "kinetic-garden", "mesa-afterglow", "porcelain-tide", "velvet-carnival",
        "arcade-afterlife", "cloud-monastery", "coral-kingdom", "harvest-moon", "lunar-embassy",
        "marble-forum", "obsidian-bloom", "paper-aviary", "sandstone-atlas", "woven-reverie",
    ];
    internal static void MapDeckArtwork(this RouteGroupBuilder account) =>
        account.MapGet("/deck-themes/{deckId}/{artwork}", HandleAsync).RequireAuthorization();

    private static async Task<IResult> HandleAsync(string deckId, string artwork, HttpContext context, IMediator mediator,
        IConfiguration configuration, IWebHostEnvironment environment, CancellationToken cancellationToken)
    {
        if (!DeckIds.Contains(deckId) || artwork is not ("back" or "faces"))
            return Results.NotFound();

        if (!await mediator.Send(new ReadSupporterPack(PlayerSession.UserId(context.User)), cancellationToken))
            return Results.Forbid();

        var directory = Path.GetFullPath(configuration["DeckArtwork:Directory"] ?? "deck-artwork", environment.ContentRootPath);
        var isBack = artwork == "back";
        var extension = isBack ? "png" : "webp";
        var path = Path.Combine(directory, $"{deckId}-{artwork}.{extension}");
        if (!File.Exists(path))
            return Results.NotFound();

        context.Response.Headers.CacheControl = "private, no-store";
        return Results.File(path, $"image/{extension}");
    }
}
