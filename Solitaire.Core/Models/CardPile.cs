namespace Solitaire.Core;

public abstract class CardPile
{
    private readonly List<Card> _cards = new();

    public IReadOnlyList<Card> Cards { get; }
    public int Count => _cards.Count;
    public Card? Top => Count == 0 ? null : _cards[^1];

    protected CardPile()
    {
        Cards = _cards.AsReadOnly();
    }

    internal virtual bool CanTake(int index)
    {
        return index >= 0 && index == Count - 1 && _cards[index].IsFaceUp;
    }

    internal abstract bool CanAccept(IReadOnlyList<Card> cards);

    internal void Add(Card card)
    {
        _cards.Add(card);
    }

    internal void RemoveFrom(int index)
    {
        _cards.RemoveRange(index, Count - index);
    }

    internal void RevealTop()
    {
        if (Count > 0)
            _cards[^1] = _cards[^1].WithFaceUp(true);
    }

    internal void Restore(IReadOnlyList<Card> cards)
    {
        _cards.Clear();
        _cards.AddRange(cards);
    }
}
