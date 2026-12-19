using System.Diagnostics;
using Solitaire.Core;

namespace Solitaire;

internal sealed class MainForm : Form
{
    private readonly Game _game = new();
    private readonly Stopwatch _clock = new();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 250 };
    private readonly GameBoard _board;
    private readonly Button _undoButton;
    private readonly Label _moves;
    private readonly Label _time;
    private readonly Label _status;

    public MainForm()
    {
        Text = "Косынка";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1060, 720);
        MinimumSize = new Size(730, 580);
        Font = new Font("Segoe UI", 11);
        BackColor = Color.FromArgb(19, 53, 42);
        ForeColor = Color.White;

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 68));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        Controls.Add(layout);

        var bar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
            Margin = Padding.Empty, Padding = new Padding(18, 10, 18, 8) };
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        bar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty };
        var newButton = MakeButton("Новая игра", 128);
        _undoButton = MakeButton("Отмена", 106);
        actions.Controls.Add(newButton);
        actions.Controls.Add(_undoButton);
        bar.Controls.Add(actions, 0, 0);

        var stats = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false,
            FlowDirection = FlowDirection.RightToLeft, Margin = Padding.Empty };
        _time = new Label { AutoSize = true, Margin = new Padding(18, 13, 4, 0) };
        _moves = new Label { AutoSize = true, Margin = new Padding(4, 13, 4, 0) };
        stats.Controls.Add(_time);
        stats.Controls.Add(_moves);
        bar.Controls.Add(stats, 1, 0);
        layout.Controls.Add(bar, 0, 0);

        _board = new GameBoard(_game) { Dock = DockStyle.Fill, Margin = Padding.Empty };
        layout.Controls.Add(_board, 0, 1);
        _status = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(18, 0, 8, 0), ForeColor = Color.FromArgb(214, 235, 223) };
        layout.Controls.Add(_status, 0, 2);

        newButton.Click += (_, _) => StartNewGame();
        _undoButton.Click += (_, _) => UndoMove();
        _board.Played += (_, _) => BoardPlayed();
        _timer.Tick += (_, _) => UpdateTime();
        Shown += (_, _) => _clock.Start();

        _timer.Start();
        UpdateInfo(GameBoard.Help);
    }

    private static Button MakeButton(string text, int width)
    {
        var button = new Button { Text = text, Width = width, Height = 40, FlatStyle = FlatStyle.Flat,
            Margin = new Padding(0, 3, 10, 0), BackColor = Color.FromArgb(35, 83, 67),
            ForeColor = Color.White, Cursor = Cursors.Hand };
        button.FlatAppearance.BorderColor = Color.FromArgb(89, 135, 115);
        return button;
    }

    private void StartNewGame()
    {
        _game.NewGame();
        _clock.Restart();
        _board.AutoScrollPosition = Point.Empty;
        _board.ClearSelection();
        UpdateInfo(GameBoard.Help);
    }

    private void UndoMove()
    {
        bool wasWon = _game.IsWon;
        if (!_game.Undo())
            return;

        if (wasWon)
            _clock.Start();
        _board.ClearSelection();
        UpdateInfo("Последнее действие отменено.");
    }

    private void BoardPlayed()
    {
        if (_game.IsWon)
            _clock.Stop();

        UpdateInfo(_game.IsWon ? "Победа! Все 52 карты собраны по мастям." : _board.LastAction);
    }

    private void UpdateInfo(string message)
    {
        _undoButton.Enabled = _game.CanUndo;
        _undoButton.BackColor = _game.CanUndo ? Color.FromArgb(35, 83, 67) : Color.FromArgb(131, 165, 149);
        _moves.Text = $"Ходы  {_game.MoveCount}";
        _status.Text = message;
        UpdateTime();
    }

    private void UpdateTime()
    {
        TimeSpan time = _clock.Elapsed;
        _time.Text = $"Время  {(int)time.TotalMinutes:00}:{time.Seconds:00}";
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _timer.Dispose();

        base.Dispose(disposing);
    }
}
