using System.Text.Json;
using Mediator;
using Joelitaire.Modules.Gameplay;

namespace Joelitaire.Modules.Solo;

public sealed class CreateGameHandler(SoloDb database, TimeProvider time)
    : ICommandHandler<CreateGameCommand, SoloView>
{
    public async ValueTask<SoloView> Handle(CreateGameCommand command, CancellationToken cancellation)
    {
        var now = time.GetUtcNow();
        var game = SoloGame.Deal(command.DrawCount, deadline: null, timerMinutes: command.TimerMinutes);
        var view = game.Read(now);
        database.Games.Add(new SoloRecord
        {
            Id = view.Id,
            OwnerId = command.Owner,
            Outcome = view.Outcome,
            Version = view.Version,
            State = JsonSerializer.Serialize(game.Snapshot()),
            DrawCount = command.DrawCount,
            TimerMinutes = command.TimerMinutes,
            Score = view.Score
        });
        await database.SaveChangesAsync(cancellation).ConfigureAwait(false);
        GameTelemetry.Started("solo");
        return view;
    }
}
