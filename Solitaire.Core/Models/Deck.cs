namespace Solitaire.Core;

internal static class Deck
{
    internal static Card[] CreateShuffled()
    {
        var cards = new List<Card>(52);

        foreach (Suit suit in Enum.GetValues<Suit>())
        {
            for (int rank = 1; rank <= 13; rank++)
                cards.Add(new Card(suit, rank));
        }

        // Фишер — Йетс: по очереди заполняем случайной картой конец массива.
        Card[] result = cards.ToArray();
        for (int i = result.Length - 1; i > 0; i--)
        {
            int j = Random.Shared.Next(i + 1);
            (result[i], result[j]) = (result[j], result[i]);
        }

        return result;
    }
}
