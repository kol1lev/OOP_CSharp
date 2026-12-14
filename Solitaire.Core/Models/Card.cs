namespace Solitaire.Core;

public enum Suit
{
    Clubs,
    Diamonds,
    Hearts,
    Spades
}

public sealed class Card
{
    public Suit Suit { get; }
    public int Rank { get; }
    public bool IsFaceUp { get; }
    public bool IsRed => Suit is Suit.Diamonds or Suit.Hearts;

    public Card(Suit suit, int rank, bool isFaceUp = false)
    {
        if (!Enum.IsDefined(suit))
            throw new ArgumentOutOfRangeException(nameof(suit));
        if (rank < 1 || rank > 13)
            throw new ArgumentOutOfRangeException(nameof(rank));

        Suit = suit;
        Rank = rank;
        IsFaceUp = isFaceUp;
    }

    internal Card WithFaceUp(bool isFaceUp)
    {
        return IsFaceUp == isFaceUp ? this : new Card(Suit, Rank, isFaceUp);
    }
}
