using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Nardy.App.Controls;

namespace Nardy.App.Views;

/// <summary>
/// Единый вид партии для всех голов: доска, панель управления и статус. Логики и состояния игры нет —
/// всё в <c>MainViewModel</c> (backend.md §6). Раскладка адаптивная: в узком окне (портрет телефона) доска сверху
/// на всю ширину и панель под ней, в широком — доска слева и панель 320 dp справа.
/// </summary>
public sealed partial class GameScreen : UserControl
{
    private const double WideMinWidth = 640;
    private const double PanelWidth = 320;
    private const double BoardAspectRatio = 1.5;
    private const double PanelMargin = 8;

    private readonly Grid _root;
    private readonly BoardView _board;
    private readonly Border _panel;
    private bool? _isWide;

    /// <summary>Создаёт вид.</summary>
    public GameScreen()
    {
        AvaloniaXamlLoader.Load(this);
        _root = this.FindControl<Grid>("Root")!;
        _board = this.FindControl<BoardView>("Board")!;
        _panel = this.FindControl<Border>("Panel")!;
        SizeChanged += OnGameScreenSizeChanged;
    }

    private void OnGameScreenSizeChanged(object? sender, SizeChangedEventArgs e) =>
        ApplyLayout(e.NewSize.Width);

    private void ApplyLayout(double width)
    {
        if (width <= 0)
        {
            return;
        }

        var wide = width >= WideMinWidth;
        if (wide != _isWide)
        {
            _isWide = wide;
            if (wide)
            {
                _root.ColumnDefinitions = new ColumnDefinitions($"*,{PanelWidth}");
                _root.RowDefinitions = new RowDefinitions("*");
                Grid.SetRow(_board, 0);
                Grid.SetColumn(_board, 0);
                Grid.SetRow(_panel, 0);
                Grid.SetColumn(_panel, 1);
                _panel.Margin = new Thickness(PanelMargin);
                _board.Height = double.NaN;
            }
            else
            {
                _root.ColumnDefinitions = new ColumnDefinitions("*");
                _root.RowDefinitions = new RowDefinitions("Auto,*");
                Grid.SetRow(_board, 0);
                Grid.SetColumn(_board, 0);
                Grid.SetRow(_panel, 1);
                Grid.SetColumn(_panel, 0);
                _panel.Margin = new Thickness(PanelMargin, 0, PanelMargin, PanelMargin);
            }
        }

        if (!wide)
        {
            _board.Height = width / BoardAspectRatio;
        }
    }
}
