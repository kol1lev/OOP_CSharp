namespace Solitaire.Core;

public sealed class FoundationPile : CardPile
{
    public Suit Suit { get; }

    internal FoundationPile(Suit suit)
    {
        Suit = suit;
    }

    internal override bool CanAccept(IReadOnlyList<Card> cards)
    {
        return cards.Count == 1 && cards[0].IsFaceUp &&
            cards[0].Suit == Suit && cards[0].Rank == Count + 1;
    }
}
