using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Nardy.App.Controls;

namespace Nardy.App.Views;

/// <summary>
/// Единый вид партии для всех голов: доска, панель управления и статус. Логики и состояния игры нет —
/// всё в <c>MainViewModel</c> (backend.md §6). Раскладка: широкая — доска слева и панель 360 dp справа;
/// телефон (портрет) — компактная шапка, доска по центру, ряд действий 48 dp и нижняя шторка «Подробности»,
/// как в Go-Engine. Доска одна и переносится между хостами раскладок.
/// </summary>
public sealed partial class GameScreen : UserControl
{
    private readonly Grid _desktopLayout;
    private readonly Grid _mobileLayout;
    private readonly Border _desktopBoardHost;
    private readonly Border _mobileBoardHost;
    private readonly Panel _mobileBoardRow;
    private readonly Border _menuOverlay;
    private readonly ScrollViewer _sheetDetails;
    private readonly TextBlock _sheetChevron;
    private readonly BoardView _board;
    private bool? _wide;

    /// <summary>Создаёт вид.</summary>
    public GameScreen()
    {
        AvaloniaXamlLoader.Load(this);
        _desktopLayout = this.FindControl<Grid>("DesktopLayout")!;
        _mobileLayout = this.FindControl<Grid>("MobileLayout")!;
        _desktopBoardHost = this.FindControl<Border>("DesktopBoardHost")!;
        _mobileBoardHost = this.FindControl<Border>("MobileBoardHost")!;
        _mobileBoardRow = this.FindControl<Panel>("MobileBoardRow")!;
        _menuOverlay = this.FindControl<Border>("MenuOverlay")!;
        _sheetDetails = this.FindControl<ScrollViewer>("SheetDetails")!;
        _sheetChevron = this.FindControl<TextBlock>("SheetChevron")!;
        _board = this.FindControl<BoardView>("Board")!;
        SizeChanged += OnGameScreenSizeChanged;
        _mobileBoardRow.SizeChanged += OnMobileBoardRowSizeChanged;
    }

    private void OnGameScreenSizeChanged(object? sender, SizeChangedEventArgs e) => ApplyLayout(e.NewSize.Width, e.NewSize.Height);

    private void OnMobileBoardRowSizeChanged(object? sender, SizeChangedEventArgs e) => ApplyMobileBoardSize(e.NewSize.Width, e.NewSize.Height);

    private void ApplyLayout(double width, double height)
    {
        if (width <= 0 || height <= 0)
        {
            return;
        }

        var wide = GameLayout.IsWide(width, height);
        if (wide != _wide)
        {
            _wide = wide;
            _desktopLayout.IsVisible = wide;
            _mobileLayout.IsVisible = !wide;
            MoveBoard(wide ? _desktopBoardHost : _mobileBoardHost);
            if (wide)
            {
                _board.Width = _board.Height = double.NaN;
                _board.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch;
                _board.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Stretch;
            }
            else
            {
                _mobileLayout.RowDefinitions = new RowDefinitions("Auto,*,Auto,Auto");
                ApplyMobileBoardSize(_mobileBoardRow.Bounds.Width, _mobileBoardRow.Bounds.Height);
            }

            _menuOverlay.IsVisible = false;
        }

        if (wide)
        {
            _desktopLayout.ColumnDefinitions = new ColumnDefinitions($"*,{GameLayout.SidePanelWidth(width):0.##}");
        }
    }

    private void ApplyMobileBoardSize(double width, double height)
    {
        if (_wide != false || width <= 0 || height <= 0)
        {
            return;
        }

        var boardHeight = GameLayout.MobileBoardHeight(width, height);
        _board.Width = width;
        _board.Height = boardHeight;
        _board.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center;
        _board.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center;
    }

    private void MoveBoard(Border host)
    {
        if (ReferenceEquals(host.Child, _board))
        {
            return;
        }

        if (_board.Parent is Border previous)
        {
            previous.Child = null;
        }

        host.Child = _board;
    }

    private void OnMenuClick(object? sender, RoutedEventArgs e) => _menuOverlay.IsVisible = true;

    private void OnMenuCloseClick(object? sender, RoutedEventArgs e) => _menuOverlay.IsVisible = false;

    private void OnMenuNewGameClick(object? sender, RoutedEventArgs e) => _menuOverlay.IsVisible = false;

    private void OnSheetToggleClick(object? sender, RoutedEventArgs e)
    {
        _sheetDetails.IsVisible = !_sheetDetails.IsVisible;
        _sheetChevron.Text = _sheetDetails.IsVisible ? "▴" : "▾";
    }
}
