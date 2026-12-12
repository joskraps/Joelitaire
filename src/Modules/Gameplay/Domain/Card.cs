namespace Joelitaire.Modules.Gameplay;

public readonly record struct Card(Suit Suit, int Rank, bool FaceUp = false)
{
    public bool IsRed => Suit is Suit.Diamonds or Suit.Hearts;
}
