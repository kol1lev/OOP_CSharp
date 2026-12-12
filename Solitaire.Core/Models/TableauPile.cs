namespace Solitaire.Core;

public sealed class TableauPile : CardPile
{
    internal override bool CanTake(int index)
    {
        if (index < 0 || index >= Count || !Cards[index].IsFaceUp)
            return false;

        for (int i = index + 1; i < Count; i++)
        {
            if (!FitsOn(Cards[i], Cards[i - 1]))
                return false;
        }

        return true;
    }

    internal override bool CanAccept(IReadOnlyList<Card> cards)
    {
        if (cards.Count == 0 || !cards[0].IsFaceUp)
            return false;

        Card? top = Top;
        return top is null ? cards[0].Rank == 13 : FitsOn(cards[0], top);
    }

    private static bool FitsOn(Card card, Card below)
    {
        return card.IsFaceUp && below.IsFaceUp &&
            card.Rank == below.Rank - 1 && card.IsRed != below.IsRed;
    }
}
