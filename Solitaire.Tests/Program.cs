using System.Text;
using Solitaire.Core;

namespace Solitaire.Tests;

internal static class Program
{
    private static int Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        (string Name, Action Run)[] cases =
        {
            ("Т01 · Новая игра и добор", NewGameAndDraw),
            ("Т02 · Допустимые переносы", LegalMoves),
            ("Т03 · Отклонение неверных ходов", IllegalMoves),
            ("Т04 · Открытие карты и отмена", RevealAndUndo),
            ("Т05 · Победа и отмена победы", WinAndUndo)
        };

        int failed = 0;
        foreach (var (name, run) in cases)
        {
            try
            {
                run();
                Console.WriteLine($"ПРОЙДЕН  {name}");
            }
            catch (Exception error)
            {
                failed++;
                Console.WriteLine($"ОШИБКА   {name}: {error.Message}");
            }
        }

        Console.WriteLine($"Пройдено {cases.Length - failed} из {cases.Length}.");
        return failed == 0 ? 0 : 1;
    }

    private static void NewGameAndDraw()
    {
        var game = new Game();
        Check(game.Draw() && game.MoveCount == 1, "Добор должен дать один ход.");
        game.NewGame();
        Check(game.Stock.Count == 24 && game.Waste.Count == 0, "Неверные размеры колоды или сброса.");
        Check(game.Foundations.Count == 4 && game.Foundations.All(pile => pile.Count == 0), "Ожидаются четыре пустые ячейки.");
        Check(game.Columns.Count == 7, "Ожидаются семь столбцов.");
        Check(game.MoveCount == 0 && !game.CanUndo && !game.IsWon, "Новая игра должна сбросить состояние.");
        for (int i = 0; i < game.Columns.Count; i++)
        {
            TableauPile column = game.Columns[i];
            Check(column.Count == i + 1 && column.Top?.IsFaceUp == true, "Неверный размер столбца или верхняя карта.");
            Check(column.Cards.Count(card => card.IsFaceUp) == 1, "Открыта лишняя карта.");
        }

        var cards = game.Stock.Cards.Concat(game.Columns.SelectMany(pile => pile.Cards));
        Check(cards.Select(card => (card.Suit, card.Rank)).Distinct().Count() == 52, "Нужны 52 разные карты.");
        Check(game.Stock.Cards.All(card => !card.IsFaceUp), "Колода должна лежать рубашкой вверх.");

        Card[] order = game.Stock.Cards.ToArray();
        for (int i = 0; i < order.Length; i++)
        {
            Check(game.Draw(), "Должна открываться одна карта.");
            Check(game.Waste.Count == i + 1 && game.Stock.Count == order.Length - i - 1, "Изменилась лишняя карта.");
            Check(game.Waste.Top?.IsFaceUp == true, "Верх сброса должен открыться.");
        }

        Check(game.Draw() && game.Waste.Count == 0 && Describe(game.Stock.Cards).SequenceEqual(Describe(order)), "Неверный возврат из сброса.");
        Check(game.MoveCount == 25 && game.Undo(), "Отмена должна вернуть пустую колоду.");
        Check(game.Stock.Count == 0 && game.Waste.Count == 24 && game.MoveCount == 24, "Сбой отмены возврата.");
    }

    private static void LegalMoves()
    {
        Game game = EmptyGame();
        TableauPile source = game.Columns[0];
        TableauPile target = game.Columns[1];
        source.Add(new Card(Suit.Diamonds, 12, true));
        source.Add(new Card(Suit.Clubs, 11, true));
        target.Add(new Card(Suit.Spades, 13, true));

        Check(game.TryMove(source, 0, target), "Дама и валет должны лечь на короля.");
        Check(source.Count == 0 && target.Count == 3, "Весь ряд должен перейти в другой столбец.");
        Check(target.Cards[1].Rank == 12 && target.Top?.Rank == 11, "Порядок ряда должен сохраниться.");

        game.Waste.Add(new Card(Suit.Hearts, 1, true));
        FoundationPile hearts = game.Foundations.Single(pile => pile.Suit == Suit.Hearts);
        Check(game.TryMove(game.Waste, 0, hearts), "Туз червей должен лечь в свою ячейку.");
        Check(hearts.Top?.Rank == 1 && game.Waste.Count == 0, "Туз должен исчезнуть из сброса.");
        Check(game.MoveCount == 2, "Счётчик должен учесть оба переноса.");
    }

    private static void IllegalMoves()
    {
        Game game = EmptyGame();
        TableauPile source = game.Columns[0];
        TableauPile target = game.Columns[1];
        source.Add(new Card(Suit.Hearts, 8));
        source.Add(new Card(Suit.Diamonds, 6, true));
        target.Add(new Card(Suit.Hearts, 7, true));
        Card? top = source.Top;

        Check(!game.Draw() && !game.Undo(), "Для пустых колоды, сброса и истории нет действий.");
        Check(!game.TryMove(source, 1, target), "Нельзя класть красную карту на красную.");
        Check(!game.TryMove(source, 0, target), "Нельзя брать закрытую карту.");
        Check(!game.TryMove(source, 1, game.Columns[2]), "В пустой столбец нужен король.");
        Check(!game.TryMove(source, 1, game.Foundations[1]), "Пустую ячейку масти начинает туз.");
        Check(!game.TryMove(source, 1, game.Waste), "Столбец нельзя сложить в сброс.");
        Check(!game.TryMove(source, 1, new Game().Columns[0]), "Чужая стопка недопустима.");
        Check(source.Top == top && source.Count == 2 && target.Count == 1 && game.MoveCount == 0, "Неверные ходы изменили состояние.");
    }

    private static void RevealAndUndo()
    {
        Game game = EmptyGame();
        TableauPile source = game.Columns[0];
        TableauPile target = game.Columns[1];
        source.Add(new Card(Suit.Clubs, 8));
        source.Add(new Card(Suit.Hearts, 13, true));

        Check(game.TryMove(source, 1, target), "Король может занять пустой столбец.");
        Check(source.Top?.IsFaceUp == true && source.Top.Rank == 8, "Восьмёрка должна открыться.");
        Check(game.Undo(), "Ход должен отменяться.");
        Check(source.Cards[0].IsFaceUp == false && source.Top?.Rank == 13, "Исходный столбец должен восстановиться.");
        Check(target.Count == 0 && game.MoveCount == 0 && !game.CanUndo, "Цель и счётчик должны восстановиться.");
    }

    private static void WinAndUndo()
    {
        Game game = EmptyGame();
        foreach (FoundationPile pile in game.Foundations)
        {
            int limit = pile.Suit == Suit.Spades ? 12 : 13;
            for (int rank = 1; rank <= limit; rank++)
                pile.Add(new Card(pile.Suit, rank, true));
        }

        TableauPile source = game.Columns[0];
        source.Add(new Card(Suit.Spades, 13, true));
        FoundationPile spades = game.Foundations.Single(pile => pile.Suit == Suit.Spades);
        Check(!game.IsWon, "51 карта ещё не образует победу.");
        Check(game.TryMove(source, 0, spades) && game.IsWon, "Последний король должен дать победу.");
        Check(!game.Draw() && !game.CanSelect(spades, 12), "После победы новые ходы недопустимы.");
        Check(game.Undo() && !game.IsWon && source.Top?.Rank == 13, "Отмена должна снять победу и вернуть короля.");
    }

    private static Game EmptyGame()
    {
        var game = new Game();
        game.Stock.Restore(Array.Empty<Card>());
        foreach (TableauPile column in game.Columns)
            column.Restore(Array.Empty<Card>());

        return game;
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private static IEnumerable<(Suit Suit, int Rank, bool IsFaceUp)> Describe(IEnumerable<Card> cards)
    {
        return cards.Select(card => (card.Suit, card.Rank, card.IsFaceUp));
    }
}
