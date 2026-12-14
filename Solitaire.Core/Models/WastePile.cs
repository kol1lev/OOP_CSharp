namespace Solitaire.Core;

public sealed class WastePile : CardPile
{
    internal override bool CanAccept(IReadOnlyList<Card> cards) => false;
}
