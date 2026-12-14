namespace Solitaire.Core;

public sealed class Game
{
    private readonly CardPile[] _piles;
    private readonly Stack<Card[][]> _history = new();

    public StockPile Stock { get; } = new();
    public WastePile Waste { get; } = new();
    public IReadOnlyList<FoundationPile> Foundations { get; }
    public IReadOnlyList<TableauPile> Columns { get; }
    public int MoveCount => _history.Count;
    public bool CanUndo => MoveCount > 0;
    public bool IsWon => Foundations.All(pile => pile.Count == 13);

    public Game()
    {
        var foundations = new List<FoundationPile>();
        foreach (Suit suit in Enum.GetValues<Suit>())
            foundations.Add(new FoundationPile(suit));
        Foundations = foundations.AsReadOnly();

        var columns = new List<TableauPile>();
        for (int i = 0; i < 7; i++)
            columns.Add(new TableauPile());
        Columns = columns.AsReadOnly();

        var piles = new List<CardPile> { Stock, Waste };
        piles.AddRange(Foundations);
        piles.AddRange(Columns);
        _piles = piles.ToArray();

        NewGame();
    }

    public void NewGame()
    {
        foreach (CardPile pile in _piles)
            pile.Restore(Array.Empty<Card>());
        _history.Clear();

        Card[] deck = Deck.CreateShuffled();
        int next = 0;
        for (int column = 0; column < Columns.Count; column++)
        {
            for (int row = 0; row <= column; row++)
                Columns[column].Add(deck[next++]);

            Columns[column].RevealTop();
        }

        for (int i = next; i < deck.Length; i++)
            Stock.Add(deck[i]);
    }

    public bool Draw()
    {
        if (IsWon || (Stock.Count == 0 && Waste.Count == 0))
            return false;

        SaveState();
        if (Stock.Top is Card card)
        {
            Stock.RemoveFrom(Stock.Count - 1);
            Waste.Add(card.WithFaceUp(true));
        }
        else
        {
            for (int i = Waste.Count - 1; i >= 0; i--)
                Stock.Add(Waste.Cards[i].WithFaceUp(false));

            Waste.RemoveFrom(0);
        }

        return true;
    }

    public bool CanSelect(CardPile source, int index)
    {
        return !IsWon && _piles.Contains(source) && source.CanTake(index);
    }

    public bool TryMove(CardPile source, int index, CardPile destination)
    {
        if (source == destination || !_piles.Contains(destination) || !CanSelect(source, index))
            return false;

        Card[] cards = source.Cards.Skip(index).ToArray();
        if (!destination.CanAccept(cards))
            return false;

        SaveState();
        source.RemoveFrom(index);
        foreach (Card card in cards)
            destination.Add(card);

        if (source is TableauPile)
            source.RevealTop();

        return true;
    }

    public bool Undo()
    {
        if (!CanUndo)
            return false;

        Card[][] state = _history.Pop();
        for (int i = 0; i < _piles.Length; i++)
            _piles[i].Restore(state[i]);

        return true;
    }

    private void SaveState()
    {
        // Снимок копирует порядок карт. Сами карты неизменяемы.
        var state = new Card[_piles.Length][];
        for (int i = 0; i < _piles.Length; i++)
            state[i] = _piles[i].Cards.ToArray();

        _history.Push(state);
    }
}
