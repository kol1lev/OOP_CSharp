namespace Solitaire.Core;

public sealed class StockPile : CardPile
{
    internal override bool CanTake(int index) => false;

    internal override bool CanAccept(IReadOnlyList<Card> cards) => false;
}
