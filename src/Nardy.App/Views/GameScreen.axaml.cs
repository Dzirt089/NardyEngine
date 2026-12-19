using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Nardy.App.Controls;
using Nardy.App.ViewModels;

namespace Nardy.App.Views;

/// <summary>
/// Единый вид для всех голов: лобби (<see cref="LobbyView"/>) и экран-арена (спека 16, D-021). Логики и состояния игры нет —
/// всё в <c>MainViewModel</c> (backend.md §6). Здесь только раскладка: портрет — верхняя строка, плашки игроков, доска,
/// плавающая панель действий внизу; широкий экран — плашки в верхней строке, доска слева, панель действий справа внизу.
/// Шторки «Настройки» и «Подробности» открываются иконками. Клавиши (спека 17, §3.5): Пробел или Enter — главная кнопка,
/// Ctrl+Z или Backspace — «Отмена хода», Esc — закрыть шторку.
/// </summary>
public sealed partial class GameScreen : UserControl
{
    private const double BoardHostPadding = 16;
    private const double PlatesMaxWidth = 640;
    private const double TopBarIconsLeft = 60;
    private const double TopBarIconsRight = 112;
    private const double PlateVerticalMargin = 4;
    private const double PlateSideMargin = 8;
    private const double SheetCornerRadius = 18;
    private const double SheetMaxWidthPortrait = 560;
    private const double SheetHeightShare = 0.85;
    private const double ActionEdgeMargin = 12;
    private const double ActionBottomMargin = 10;
    private const string SettingsTitle = "Настройки";
    private const string DetailsTitle = "Подробности";
    private const int ColorDrawRollMs = 1300;
    private const int ColorDrawResultMs = 2200;
    private const int ColorDrawReducedRollMs = 450;
    private const int ColorDrawReducedResultMs = 900;

    private readonly Grid _arena;
    private readonly Grid _plates;
    private readonly Border _boardHost;
    private readonly Grid _rail;
    private readonly Border _moveLogCard;
    private readonly Border _actionBar;
    private readonly StackPanel _actionStack;
    private readonly Control _arenaTitle;
    private readonly Control _railHint;
    private readonly Control _resultCard;
    private TopLevel? _keyboardSource;
    private readonly Border _sheetOverlay;
    private readonly Border _sheetCard;
    private readonly TextBlock _sheetTitle;
    private readonly Control _settingsSheet;
    private readonly Control _detailsSheet;
    private readonly BoardView _board;
    private readonly DispatcherTimer _colorDrawTimer;
    private MainViewModel? _colorDrawViewModel;
    private bool? _wide;
    private Size _hostSize;

    /// <summary>Создаёт вид.</summary>
    public GameScreen()
    {
        AvaloniaXamlLoader.Load(this);
        _arena = this.FindControl<Grid>("Arena")!;
        _plates = this.FindControl<Grid>("Plates")!;
        _boardHost = this.FindControl<Border>("BoardHost")!;
        _rail = this.FindControl<Grid>("Rail")!;
        _moveLogCard = this.FindControl<Border>("MoveLogCard")!;
        _actionBar = this.FindControl<Border>("ActionBar")!;
        _actionStack = this.FindControl<StackPanel>("ActionStack")!;
        _arenaTitle = this.FindControl<Border>("ArenaTitle")!;
        _railHint = this.FindControl<Border>("RailHint")!;
        _resultCard = this.FindControl<Border>("ResultCard")!;
        _sheetOverlay = this.FindControl<Border>("SheetOverlay")!;
        _sheetCard = this.FindControl<Border>("SheetCard")!;
        _sheetTitle = this.FindControl<TextBlock>("SheetTitle")!;
        _settingsSheet = this.FindControl<SettingsSheet>("SettingsSheet")!;
        _detailsSheet = this.FindControl<DetailsSheet>("DetailsSheet")!;
        _board = this.FindControl<BoardView>("Board")!;
        _settingsSheet.FindControl<Button>("SheetNewGameButton")!.Click += OnSheetCloseClick;
        SizeChanged += OnGameScreenSizeChanged;
        _boardHost.SizeChanged += OnBoardHostSizeChanged;
        _colorDrawTimer = new DispatcherTimer();
        _colorDrawTimer.Tick += OnColorDrawTick;
        DataContextChanged += OnColorDrawDataContextChanged;
    }

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _keyboardSource = TopLevel.GetTopLevel(this);
        _keyboardSource?.AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
        BindColorDrawTimer(DataContext as MainViewModel);
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _keyboardSource?.RemoveHandler(KeyDownEvent, OnKeyDown);
        _keyboardSource = null;
        BindColorDrawTimer(null);
        base.OnDetachedFromVisualTree(e);
    }

    private void OnColorDrawDataContextChanged(object? sender, EventArgs e) => BindColorDrawTimer(DataContext as MainViewModel);

    private void BindColorDrawTimer(MainViewModel? viewModel)
    {
        if (ReferenceEquals(_colorDrawViewModel, viewModel))
        {
            return;
        }

        if (_colorDrawViewModel is not null)
        {
            _colorDrawViewModel.PropertyChanged -= OnColorDrawPropertyChanged;
        }

        _colorDrawViewModel = viewModel;
        if (_colorDrawViewModel is not null)
        {
            _colorDrawViewModel.PropertyChanged += OnColorDrawPropertyChanged;
        }

        UpdateColorDrawTimer();
    }

    private void OnColorDrawPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.IsColorDrawOpen) or nameof(MainViewModel.ColorDrawStage) or nameof(MainViewModel.IsArenaOpen))
        {
            UpdateColorDrawTimer();
        }
    }

    private void UpdateColorDrawTimer()
    {
        _colorDrawTimer.Stop();
        if (_colorDrawViewModel is not { IsColorDrawOpen: true, IsArenaOpen: true } viewModel)
        {
            return;
        }

        // Каждый этап баннера показывается отдельно: бросок соперника, бросок человека, итог.
        var result = viewModel.ColorDrawStage == ColorDrawStage.Result;
        var reduce = viewModel.ReduceMotion;
        _colorDrawTimer.Interval = TimeSpan.FromMilliseconds(
            result
                ? reduce ? ColorDrawReducedResultMs : ColorDrawResultMs
                : reduce ? ColorDrawReducedRollMs : ColorDrawRollMs);
        _colorDrawTimer.Start();
    }

    private void OnColorDrawTick(object? sender, EventArgs e)
    {
        if (_colorDrawViewModel is { IsColorDrawOpen: true, IsArenaOpen: true } viewModel)
        {
            viewModel.AdvanceColorDraw();
        }
        else
        {
            _colorDrawTimer.Stop();
        }
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && _sheetOverlay.IsVisible)
        {
            _sheetOverlay.IsVisible = false;
            e.Handled = true;
            return;
        }

        if (_sheetOverlay.IsVisible || DataContext is not MainViewModel viewModel || !viewModel.IsArenaOpen)
        {
            return;
        }

        if (viewModel.IsColorDrawOpen)
        {
            if (e.Key is Key.Space or Key.Enter)
            {
                viewModel.AdvanceColorDraw();
                e.Handled = true;
            }

            return;
        }

        var command = e.Key switch
        {
            Key.Space or Key.Enter => viewModel.PrimaryActionCommand,
            Key.Back => viewModel.UndoCommand,
            Key.Z when e.KeyModifiers.HasFlag(KeyModifiers.Control) => viewModel.UndoCommand,
            _ => null,
        };
        if (command is not null && command.CanExecute(null))
        {
            command.Execute(null);
            e.Handled = true;
        }
    }

    private void OnGameScreenSizeChanged(object? sender, SizeChangedEventArgs e) => ApplyLayout(e.NewSize.Width, e.NewSize.Height);

    private void OnBoardHostSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        _hostSize = e.NewSize;
        FitBoardIntoHost();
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
            if (wide)
            {
                ArrangeWide();
            }
            else
            {
                ArrangePortrait();
            }

            ArrangeSheet(wide);
        }

        _sheetCard.MaxHeight = wide ? double.PositiveInfinity : height * SheetHeightShare;
        if (_hostSize.Width <= 0 || _hostSize.Height <= 0)
        {
            var (areaWidth, areaHeight) = GameLayout.ArenaBoardArea(width, height, wide);
            _hostSize = new Size(areaWidth, areaHeight);
        }

        FitBoardIntoHost();
    }

    private void ArrangePortrait()
    {
        _arena.RowDefinitions = new RowDefinitions(
            $"{GameLayout.ArenaTopBarHeight:0.##},{GameLayout.ArenaPlatesHeight:0.##},*,{GameLayout.ArenaActionBarHeight:0.##}");
        _arena.ColumnDefinitions = new ColumnDefinitions("*,0");
        _arenaTitle.IsVisible = true;
        _railHint.IsVisible = false;
        Place(_resultCard, row: 2, column: 0, columnSpan: 2);

        Place(_plates, row: 1, column: 0, columnSpan: 2);
        _plates.Margin = new Thickness(PlateSideMargin, PlateVerticalMargin);
        _plates.MaxWidth = double.PositiveInfinity;
        _plates.HorizontalAlignment = HorizontalAlignment.Stretch;

        Place(_boardHost, row: 2, column: 0, columnSpan: 2);
        Place(_rail, row: 3, column: 0, columnSpan: 2);
        _rail.RowDefinitions = new RowDefinitions("0,Auto");
        _rail.HorizontalAlignment = HorizontalAlignment.Center;
        _rail.VerticalAlignment = VerticalAlignment.Center;
        _rail.Margin = new Thickness(ActionEdgeMargin, 0, ActionEdgeMargin, ActionBottomMargin);
        _moveLogCard.IsVisible = false;
        _actionBar.HorizontalAlignment = HorizontalAlignment.Center;
        _actionBar.VerticalAlignment = VerticalAlignment.Center;
        _actionBar.Margin = new Thickness(0);
        _actionStack.Orientation = Orientation.Horizontal;
    }

    private void ArrangeWide()
    {
        _arena.RowDefinitions = new RowDefinitions($"{GameLayout.ArenaTopBarHeight:0.##},*");
        _arena.ColumnDefinitions = new ColumnDefinitions($"*,{GameLayout.ArenaActionRailWidth:0.##}");
        _arenaTitle.IsVisible = false;
        _railHint.IsVisible = true;
        Place(_resultCard, row: 1, column: 0, columnSpan: 1);

        // Плашки — в верхней строке между иконками, чтобы доске досталась вся высота.
        Place(_plates, row: 0, column: 0, columnSpan: 2);
        _plates.Margin = new Thickness(TopBarIconsLeft, PlateVerticalMargin, TopBarIconsRight, 0);
        _plates.MaxWidth = PlatesMaxWidth;
        _plates.HorizontalAlignment = HorizontalAlignment.Center;

        Place(_boardHost, row: 1, column: 0, columnSpan: 1);
        Place(_rail, row: 1, column: 1, columnSpan: 1);
        _rail.RowDefinitions = new RowDefinitions("*,Auto");
        _rail.HorizontalAlignment = HorizontalAlignment.Stretch;
        _rail.VerticalAlignment = VerticalAlignment.Stretch;
        _rail.Margin = new Thickness(0);
        _moveLogCard.IsVisible = true;
        _moveLogCard.Margin = new Thickness(8, 8, 12, 8);
        _actionBar.HorizontalAlignment = HorizontalAlignment.Stretch;
        _actionBar.VerticalAlignment = VerticalAlignment.Bottom;
        _actionBar.Margin = new Thickness(0, 0, ActionEdgeMargin, ActionEdgeMargin);
        _actionStack.Orientation = Orientation.Vertical;
    }

    private void ArrangeSheet(bool wide)
    {
        if (wide)
        {
            _sheetCard.HorizontalAlignment = HorizontalAlignment.Right;
            _sheetCard.VerticalAlignment = VerticalAlignment.Stretch;
            _sheetCard.Width = GameLayout.SheetWidth;
            _sheetCard.MaxWidth = double.PositiveInfinity;
            _sheetCard.CornerRadius = new CornerRadius(SheetCornerRadius, 0, 0, SheetCornerRadius);
        }
        else
        {
            _sheetCard.HorizontalAlignment = HorizontalAlignment.Stretch;
            _sheetCard.VerticalAlignment = VerticalAlignment.Bottom;
            _sheetCard.Width = double.NaN;
            _sheetCard.MaxWidth = SheetMaxWidthPortrait;
            _sheetCard.CornerRadius = new CornerRadius(SheetCornerRadius, SheetCornerRadius, 0, 0);
        }
    }

    private static void Place(Control control, int row, int column, int columnSpan)
    {
        Grid.SetRow(control, row);
        Grid.SetColumn(control, column);
        Grid.SetColumnSpan(control, columnSpan);
    }

    private void FitBoardIntoHost()
    {
        var (boardWidth, boardHeight) = GameLayout.FitBoard(
            Math.Max(0, _hostSize.Width - BoardHostPadding),
            Math.Max(0, _hostSize.Height - BoardHostPadding));
        if (boardWidth <= 0 || boardHeight <= 0)
        {
            _board.Width = _board.Height = double.NaN;
            return;
        }

        _board.Width = boardWidth;
        _board.Height = boardHeight;
        _board.HorizontalAlignment = HorizontalAlignment.Center;
        _board.VerticalAlignment = VerticalAlignment.Center;
    }

    private void OpenSheet(Control content, string title)
    {
        _settingsSheet.IsVisible = ReferenceEquals(content, _settingsSheet);
        _detailsSheet.IsVisible = ReferenceEquals(content, _detailsSheet);
        _sheetTitle.Text = title;
        _sheetOverlay.IsVisible = true;
    }

    private void OnSettingsClick(object? sender, RoutedEventArgs e) => OpenSheet(_settingsSheet, SettingsTitle);

    private void OnDetailsClick(object? sender, RoutedEventArgs e) => OpenSheet(_detailsSheet, DetailsTitle);

    private void OnSheetCloseClick(object? sender, RoutedEventArgs e) => _sheetOverlay.IsVisible = false;
}
