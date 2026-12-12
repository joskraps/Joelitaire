namespace Joelitaire.Modules.Gameplay;

public sealed record BoardSnapshot(List<Card> Stock, List<Card> Waste, List<Card>[] Tableau, List<Card>[] Foundations);
