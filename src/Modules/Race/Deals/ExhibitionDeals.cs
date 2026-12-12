using Joelitaire.Modules.Gameplay;

namespace Joelitaire.Modules.Race;

internal static class ExhibitionDeals
{
    public static KlondikeBoard Choose(int drawCount, bool guaranteedSolvable) =>
        guaranteedSolvable ? VerifiedDeals.Choose(drawCount) : KlondikeBoard.Deal();
}
