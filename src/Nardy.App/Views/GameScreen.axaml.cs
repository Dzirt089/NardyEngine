using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Nardy.App.Controls;

namespace Nardy.App.Views;

/// <summary>
/// Единый вид партии для всех голов: доска и панель (<see cref="GamePanel"/>). Логики и состояния игры нет —
/// всё в <c>MainViewModel</c> (backend.md §6). Раскладка: широкая — доска слева (вписана 3:2 по центру),
/// узкая панель 300 dp справа; портрет — компактная шапка, доска на всю ширину (2:3), панель под ней.
/// Доска одна и переносится между хостами раскладок; правое меню (☰) общее.
/// </summary>
public sealed partial class GameScreen : UserControl
{
    private const double BoardHostPadding = 16;

    private readonly Grid _desktopLayout;
    private readonly Grid _mobileLayout;
    private readonly Border _desktopBoardHost;
    private readonly Border _mobileBoardHost;
    private readonly Border _menuOverlay;
    private readonly BoardView _board;
    private bool? _wide;
    private Size _desktopHostSize;

    /// <summary>Создаёт вид.</summary>
    public GameScreen()
    {
        AvaloniaXamlLoader.Load(this);
        _desktopLayout = this.FindControl<Grid>("DesktopLayout")!;
        _mobileLayout = this.FindControl<Grid>("MobileLayout")!;
        _desktopBoardHost = this.FindControl<Border>("DesktopBoardHost")!;
        _mobileBoardHost = this.FindControl<Border>("MobileBoardHost")!;
        _menuOverlay = this.FindControl<Border>("MenuOverlay")!;
        _board = this.FindControl<BoardView>("Board")!;
        SizeChanged += OnGameScreenSizeChanged;
        _desktopBoardHost.SizeChanged += OnDesktopBoardHostSizeChanged;
    }

    private void OnGameScreenSizeChanged(object? sender, SizeChangedEventArgs e) => ApplyLayout(e.NewSize.Width, e.NewSize.Height);

    private void OnDesktopBoardHostSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        _desktopHostSize = e.NewSize;
        ApplyWideBoardSize();
    }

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
            _menuOverlay.IsVisible = false;
        }

        if (wide)
        {
            _desktopLayout.ColumnDefinitions = new ColumnDefinitions($"*,{GameLayout.SidePanelWidth(width):0.##}");
            ApplyWideBoardSize();
        }
        else
        {
            ApplyPortraitRows(width, height);
        }
    }

    private void ApplyPortraitRows(double width, double height)
    {
        var availableForBoard = Math.Max(0, height - GameLayout.MobileHeaderHeight - GameLayout.MinPanelHeight);
        var boardHeight = GameLayout.MobileBoardHeight(width, availableForBoard);
        var rows = GameLayout.PortraitRows(height, boardHeight);
        _mobileLayout.RowDefinitions = new RowDefinitions($"{rows.Header:0.##},{rows.Board:0.##},{rows.Panel:0.##}");
        if (rows.Board > 0)
        {
            _board.Width = width;
            _board.Height = rows.Board;
            _board.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch;
            _board.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center;
        }
    }

    private void ApplyWideBoardSize()
    {
        if (_wide != true)
        {
            return;
        }

        var availableWidth = _desktopHostSize.Width > 0
            ? _desktopHostSize.Width - BoardHostPadding
            : Math.Max(0, _desktopLayout.Bounds.Width - GameLayout.SidePanelWidth(_desktopLayout.Bounds.Width) - BoardHostPadding);
        var availableHeight = (_desktopHostSize.Height > 0 ? _desktopHostSize.Height : _desktopLayout.Bounds.Height) - BoardHostPadding;
        availableHeight = Math.Max(0, availableHeight);
        var (boardWidth, boardHeight) = GameLayout.FitBoard(availableWidth, availableHeight);
        if (boardWidth <= 0 || boardHeight <= 0)
        {
            _board.Width = _board.Height = double.NaN;
            return;
        }

        _board.Width = boardWidth;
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
}
