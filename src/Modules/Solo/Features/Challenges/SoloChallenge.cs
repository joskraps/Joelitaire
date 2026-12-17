using Joelitaire.Modules.Gameplay;

namespace Joelitaire.Modules.Solo;

internal sealed record SoloChallenge(ChallengeKind Kind, string Name, string Rule, int Goal, int DrawCount = 1)
{
    private static readonly SoloChallenge[] Rotation =
    [
        new(ChallengeKind.FoundationBuilder, "Foundation Builder", "Build the foundations to a combined 20 cards.", 20),
        new(ChallengeKind.OnePass, "One Pass", "Clear the deal without recycling the waste.", 52),
        new(ChallengeKind.DrawThreeClear, "Draw Three Clear", "Clear this Draw Three deal.", 52, 3),
        new(ChallengeKind.TableauExplorer, "Tableau Explorer", "Uncover all 21 face-down cards in the tableau.", 21),
        new(ChallengeKind.BalancedFoundations, "Balanced Foundations", "Build each foundation to at least rank five.", 4),
    ];

    internal static SoloChallenge ForDay(int dayNumber) => Rotation[dayNumber % Rotation.Length];
    internal static SoloChallenge ForKind(ChallengeKind kind) => Rotation[(int)kind];

    internal bool AllowRecycle => Kind != ChallengeKind.OnePass;

    internal KlondikeBoard Deal(int dayNumber) =>
        VerifiedDeals.ChooseChallenge(DrawCount, dayNumber / Rotation.Length, !AllowRecycle);

    internal int Count(KlondikeBoard board) => Kind switch
    {
        ChallengeKind.TableauExplorer => Goal - board.Tableau.Sum(pile => pile.Count(card => !card.FaceUp)),
        ChallengeKind.BalancedFoundations => board.Foundations.Count(pile => pile.Count >= 5),
        _ => Math.Min(Goal, board.Foundations.Sum(pile => pile.Count)),
    };

    internal ChallengeProgress Read(KlondikeBoard board) => new(Name, Rule, Count(board), Goal, AllowRecycle);
}
