using System.Drawing.Drawing2D;
using Solitaire.Core;

namespace Solitaire;

internal sealed class GameBoard : ScrollableControl
{
    public const string Help = "Откройте карту из колоды или выберите карту, затем нажмите на стопку назначения.";

    private static readonly Color Ink = Color.FromArgb(34, 44, 43);
    private static readonly Color FeltLight = Color.FromArgb(26, 100, 72);
    private static readonly Color FeltDark = Color.FromArgb(18, 72, 55);
    private static readonly Color SoftWhite = Color.FromArgb(208, 233, 220);
    private static readonly Color Selection = Color.FromArgb(254, 210, 121);
    private readonly Game _game;

    // Области в порядке отрисовки. Последняя подходящая область лежит сверху.
    private readonly List<(Rectangle Bounds, CardPile Pile, int Index)> _hits = new();
    private CardPile? _selectedPile;
    private int _selectedIndex;

    public event EventHandler? Played;
    public string LastAction { get; private set; } = Help;

    public GameBoard(Game game)
    {
        _game = game;
        AutoScroll = true;
        DoubleBuffered = true;
        ResizeRedraw = true;
    }

    public void ClearSelection()
    {
        _selectedPile = null;
        _selectedIndex = -1;
        _hits.Clear();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (ClientSize.Width < 1 || ClientSize.Height < 1)
            return;

        Graphics graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var felt = new LinearGradientBrush(ClientRectangle, FeltLight, FeltDark, 90f);
        graphics.FillRectangle(felt, ClientRectangle);
        _hits.Clear();

        const int gap = 15;
        int width = Math.Clamp((ClientSize.Width - 44 - gap * 6) / 7, 54, 104);
        int height = width * 13 / 10;
        int left = (ClientSize.Width - width * 7 - gap * 6) / 2;
        int step = width + gap;
        int openStep = Math.Clamp(width / 3, 22, 34);
        int closedStep = Math.Max(9, width / 7);
        int longest = 0;
        foreach (TableauPile pile in _game.Columns)
        {
            int depth = 0;
            for (int i = 0; i < pile.Count - 1; i++)
                depth += pile.Cards[i].IsFaceUp ? openStep : closedStep;

            longest = Math.Max(longest, depth);
        }
        var content = new Size(0, 49 + height * 2 + 60 + longest + 16);
        if (AutoScrollMinSize != content)
            AutoScrollMinSize = content;

        int top = 49 + AutoScrollPosition.Y;
        int bottom = top + height + 60;

        var stock = new Rectangle(left, top, width, height);
        var waste = new Rectangle(left + step, top, width, height);
        DrawLabel(graphics, stock, $"Колода · {_game.Stock.Count}");
        DrawLabel(graphics, waste, "Сброс");
        DrawTop(graphics, _game.Stock, stock, _game.Waste.Count > 0 ? "↻" : "·");
        DrawTop(graphics, _game.Waste, waste, "·");

        for (int i = 0; i < _game.Foundations.Count; i++)
        {
            FoundationPile pile = _game.Foundations[i];
            var bounds = new Rectangle(left + (i + 3) * step, top, width, height);
            DrawLabel(graphics, bounds, $"{SuitSymbol(pile.Suit)}   {pile.Count}/13");
            DrawTop(graphics, pile, bounds, SuitSymbol(pile.Suit));
        }

        using var divider = new Pen(Color.FromArgb(90, SoftWhite));
        graphics.DrawLine(divider, left, bottom - 36, left + 6 * step + width, bottom - 36);

        for (int i = 0; i < _game.Columns.Count; i++)
        {
            var bounds = new Rectangle(left + i * step, bottom, width, height);
            DrawColumn(graphics, _game.Columns[i], bounds, openStep, closedStep);
        }
    }

    protected override void OnScroll(ScrollEventArgs se)
    {
        base.OnScroll(se);
        Invalidate();
    }

    private void DrawTop(Graphics graphics, CardPile pile, Rectangle bounds, string empty)
    {
        if (pile.Top is Card card)
            DrawCard(graphics, bounds, card, pile == _selectedPile);
        else
            DrawSlot(graphics, bounds, empty);

        _hits.Add((bounds, pile, pile.Count - 1));
    }

    private void DrawColumn(Graphics graphics, TableauPile pile, Rectangle bounds, int openStep, int closedStep)
    {
        if (pile.Count == 0)
        {
            DrawSlot(graphics, bounds, "K");
            _hits.Add((bounds, pile, -1));
            return;
        }

        for (int i = 0; i < pile.Count; i++)
        {
            Card card = pile.Cards[i];
            DrawCard(graphics, bounds, card, pile == _selectedPile && i >= _selectedIndex);
            _hits.Add((bounds, pile, i));
            bounds.Y += card.IsFaceUp ? openStep : closedStep;
        }
    }

    private static void DrawLabel(Graphics graphics, Rectangle bounds, string text)
    {
        using var font = new Font("Segoe UI", 9, FontStyle.Bold);
        using var brush = new SolidBrush(SoftWhite);
        using var format = new StringFormat { Alignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap };
        var label = new Rectangle(bounds.X - 7, bounds.Y - 27, bounds.Width + 14, 25);
        graphics.DrawString(text, font, brush, label, format);
    }

    private static void DrawSlot(Graphics graphics, Rectangle bounds, string symbol)
    {
        using var shape = RoundedRectangle(bounds, 8);
        using var pen = new Pen(Color.FromArgb(150, SoftWhite)) { DashStyle = DashStyle.Dash };
        using var font = new Font("Segoe UI Symbol", bounds.Width * 0.24f);
        using var brush = new SolidBrush(SoftWhite);
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        graphics.DrawPath(pen, shape);
        graphics.DrawString(symbol, font, brush, bounds, format);
    }

    private static void DrawCard(Graphics graphics, Rectangle bounds, Card card, bool selected)
    {
        using var shape = RoundedRectangle(bounds, 8);
        using var paper = new SolidBrush(card.IsFaceUp ? Color.FromArgb(255, 254, 248) : Color.FromArgb(29, 66, 82));
        using var border = new Pen(selected ? Selection : Color.FromArgb(102, 131, 123), selected ? 3 : 1);
        graphics.FillPath(paper, shape);
        graphics.DrawPath(border, shape);

        if (!card.IsFaceUp)
        {
            Rectangle inset = Rectangle.Inflate(bounds, -6, -6);
            using var innerShape = RoundedRectangle(inset, 5);
            using var innerBorder = new Pen(Color.FromArgb(121, 166, 178));
            using var backFont = new Font("Segoe UI Symbol", bounds.Width * 0.29f);
            using var backBrush = new SolidBrush(Color.FromArgb(159, 196, 202));
            using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            graphics.DrawPath(innerBorder, innerShape);
            graphics.DrawString("◇", backFont, backBrush, inset, center);
            return;
        }

        using var ink = new SolidBrush(card.IsRed ? Color.FromArgb(172, 34, 48) : Ink);
        using var cornerFont = new Font("Segoe UI Symbol", Math.Max(10, bounds.Width * 0.145f), FontStyle.Bold);
        using var suitFont = new Font("Segoe UI Symbol", bounds.Width * 0.43f);
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        string suit = SuitSymbol(card.Suit);
        graphics.DrawString($"{RankLabel(card.Rank)}{suit}", cornerFont, ink, bounds.X + 5, bounds.Y + 1);
        graphics.DrawString(suit, suitFont, ink, bounds, format);
    }

    private static GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
    {
        int diameter = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static string SuitSymbol(Suit suit) => suit switch
    {
        Suit.Clubs => "♣",
        Suit.Diamonds => "♦",
        Suit.Hearts => "♥",
        Suit.Spades => "♠",
        _ => "?"
    };

    private static string RankLabel(int rank) => rank switch
    {
        1 => "A",
        11 => "J",
        12 => "Q",
        13 => "K",
        _ => rank.ToString()
    };

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Right)
        {
            ClearSelection();
            Report(Help);
            return;
        }
        if (e.Button != MouseButtons.Left || _game.IsWon)
            return;

        Focus();
        int hit = _hits.FindLastIndex(item => item.Bounds.Contains(e.Location));
        if (hit < 0)
        {
            ClearSelection();
            Report(Help);
            return;
        }

        var (_, pile, index) = _hits[hit];
        if (pile == _game.Stock)
        {
            bool recycling = pile.Count == 0;
            bool changed = _game.Draw();
            ClearSelection();
            Report(!changed ? "Колода и сброс пусты." :
                recycling ? "Карты возвращены из сброса в колоду." : "Открыта карта из колоды.");
            return;
        }

        if (_selectedPile is not null && _selectedPile != pile)
        {
            if (_game.TryMove(_selectedPile, _selectedIndex, pile))
            {
                ClearSelection();
                Report("Ход выполнен.");
            }
            else
            {
                Report("Сюда положить выбранные карты нельзя.");
            }
            return;
        }

        if (_selectedPile == pile && _selectedIndex == index)
        {
            ClearSelection();
            Report(Help);
            return;
        }

        if (_game.CanSelect(pile, index))
        {
            _selectedPile = pile;
            _selectedIndex = index;
            Invalidate();
            Report("Выберите стопку назначения. Правый щелчок отменяет выбор.");
        }
        else
        {
            Report("Выберите открытую карту.");
        }
    }

    private void Report(string message)
    {
        LastAction = message;
        Played?.Invoke(this, EventArgs.Empty);
    }
}
