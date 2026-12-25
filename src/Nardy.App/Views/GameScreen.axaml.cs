using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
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
    private const double WideBoardHostPadding = 8;
    private const double PlatesMaxWidth = 640;
    private const double TopBarIconsLeft = 60;
    private const double TopBarIconsRight = 112;
    private const double PlateVerticalMargin = 4;
    private const double PlateSideMargin = 8;
    private const double SheetCornerRadius = 18;
    private const double SheetMaxWidthPortrait = 420;
    private const double SheetHeightShare = 0.62;
    private const double SheetShortWidth = 340;
    private const double SheetShortMargin = 12;
    private const double SheetWideMargin = 16;
    private const double SheetPortraitMargin = 12;
    private const double ActionEdgeMargin = 12;
    private const double ActionBottomMargin = 10;
    private const double PrimaryActionMobileHeight = 52;
    private const double PrimaryActionShortHeight = 44;
    private const double SecondaryActionHeight = 48;
    private const double SecondaryActionShortHeight = 42;
    private const string SettingsTitle = "Настройки";
    private const string DetailsTitle = "Подробности";
    private const int ColorDrawRollMs = 1300;
    private const int ColorDrawResultMs = 2200;
    private const int ColorDrawReducedRollMs = 450;
    private const int ColorDrawReducedResultMs = 900;

    private readonly Grid _arena;
    private readonly Grid _topBar;
    private readonly Button _homeButton;
    private readonly Button _detailsButton;
    private readonly Button _settingsButton;
    private readonly Grid _plates;
    private readonly Border _humanPlate;
    private readonly Border _opponentPlate;
    private readonly Border _boardHost;
    private readonly Grid _rail;
    private readonly Border _moveLogCard;
    private readonly Border _actionBar;
    private readonly StackPanel _actionStack;
    private readonly Button _primaryActionButton;
    private readonly UniformGrid _secondaryActions;
    private readonly Control _arenaTitle;
    private readonly Control _railHint;
    private readonly Control _resultCard;
    private TopLevel? _keyboardSource;
    private readonly Border _sheetOverlay;
    private readonly Border _sheetCard;
    private readonly TextBlock _sheetTitle;
    private readonly Control _settingsSheet;
    private readonly Control _detailsSheet;
    private readonly Control _colorDrawOverlay;
    private readonly Border _colorDrawCard;
    private readonly StackPanel _colorDrawStack;
    private readonly TextBlock _colorDrawHeading;
    private readonly Control _colorDrawHint;
    private readonly Border _colorDrawOpponentDie;
    private readonly Border _colorDrawHumanDie;
    private readonly TextBlock _colorDrawOpponentDieText;
    private readonly TextBlock _colorDrawHumanDieText;
    private readonly Control _colorDrawLabels;
    private readonly TextBlock _colorDrawText;
    private readonly Button _colorDrawNextButton;
    private readonly Control _networkLostOverlay;
    private readonly ScrollViewer _moveLogScroll;
    private readonly BoardView _board;
    private readonly DispatcherTimer _colorDrawTimer;
    private MainViewModel? _colorDrawViewModel;
    private MainViewModel? _moveLogViewModel;
    private bool? _wide;
    private bool _shortLandscape;
    private Size _hostSize;
    private double _screenWidth;
    private double _screenHeight;

    /// <summary>Создаёт вид.</summary>
    public GameScreen()
    {
        AvaloniaXamlLoader.Load(this);
        _arena = this.FindControl<Grid>("Arena")!;
        _topBar = this.FindControl<Grid>("TopBar")!;
        _homeButton = this.FindControl<Button>("HomeButton")!;
        _detailsButton = this.FindControl<Button>("DetailsButton")!;
        _settingsButton = this.FindControl<Button>("SettingsButton")!;
        _plates = this.FindControl<Grid>("Plates")!;
        _humanPlate = this.FindControl<Border>("HumanPlate")!;
        _opponentPlate = this.FindControl<Border>("OpponentPlate")!;
        _boardHost = this.FindControl<Border>("BoardHost")!;
        _rail = this.FindControl<Grid>("Rail")!;
        _moveLogCard = this.FindControl<Border>("MoveLogCard")!;
        _actionBar = this.FindControl<Border>("ActionBar")!;
        _actionStack = this.FindControl<StackPanel>("ActionStack")!;
        _primaryActionButton = this.FindControl<Button>("PrimaryActionButton")!;
        _secondaryActions = this.FindControl<UniformGrid>("SecondaryActions")!;
        _arenaTitle = this.FindControl<Border>("ArenaTitle")!;
        _railHint = this.FindControl<Border>("RailHint")!;
        _resultCard = this.FindControl<Border>("ResultCard")!;
        _sheetOverlay = this.FindControl<Border>("SheetOverlay")!;
        _sheetCard = this.FindControl<Border>("SheetCard")!;
        _sheetTitle = this.FindControl<TextBlock>("SheetTitle")!;
        _settingsSheet = this.FindControl<SettingsSheet>("SettingsSheet")!;
        _detailsSheet = this.FindControl<DetailsSheet>("DetailsSheet")!;
        _colorDrawOverlay = this.FindControl<Border>("ColorDrawOverlay")!;
        _colorDrawCard = this.FindControl<Border>("ColorDrawCard")!;
        _colorDrawStack = this.FindControl<StackPanel>("ColorDrawStack")!;
        _colorDrawHeading = this.FindControl<TextBlock>("ColorDrawHeading")!;
        _colorDrawHint = this.FindControl<TextBlock>("ColorDrawHint")!;
        _colorDrawOpponentDie = this.FindControl<Border>("ColorDrawOpponentDie")!;
        _colorDrawHumanDie = this.FindControl<Border>("ColorDrawHumanDie")!;
        _colorDrawOpponentDieText = this.FindControl<TextBlock>("ColorDrawOpponentDieText")!;
        _colorDrawHumanDieText = this.FindControl<TextBlock>("ColorDrawHumanDieText")!;
        _colorDrawLabels = this.FindControl<Grid>("ColorDrawLabels")!;
        _colorDrawText = this.FindControl<TextBlock>("ColorDrawText")!;
        _colorDrawNextButton = this.FindControl<Button>("ColorDrawNextButton")!;
        _networkLostOverlay = this.FindControl<Border>("NetworkLostOverlay")!;
        _moveLogScroll = this.FindControl<ScrollViewer>("MoveLogScroll")!;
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
        if (_keyboardSource is not null)
        {
            _keyboardSource.BackRequested += OnBackRequested;
        }

        BindColorDrawTimer(DataContext as MainViewModel);
        BindMoveLog(DataContext as MainViewModel);
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _keyboardSource?.RemoveHandler(KeyDownEvent, OnKeyDown);
        if (_keyboardSource is not null)
        {
            _keyboardSource.BackRequested -= OnBackRequested;
        }

        _keyboardSource = null;
        BindColorDrawTimer(null);
        BindMoveLog(null);
        base.OnDetachedFromVisualTree(e);
    }

    private void OnColorDrawDataContextChanged(object? sender, EventArgs e)
    {
        var viewModel = DataContext as MainViewModel;
        BindColorDrawTimer(viewModel);
        BindMoveLog(viewModel);
    }

    private void BindMoveLog(MainViewModel? viewModel)
    {
        if (ReferenceEquals(_moveLogViewModel, viewModel))
        {
            return;
        }

        if (_moveLogViewModel is not null)
        {
            _moveLogViewModel.PropertyChanged -= OnMoveLogPropertyChanged;
        }

        _moveLogViewModel = viewModel;
        if (_moveLogViewModel is not null)
        {
            _moveLogViewModel.PropertyChanged += OnMoveLogPropertyChanged;
        }
    }

    private void OnMoveLogPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.HasMoveLog))
        {
            // Журнал показывает последние ходы: после записи прокручиваем его вниз.
            Dispatcher.UIThread.Post(() => _moveLogScroll.ScrollToEnd(), DispatcherPriority.Background);
        }
    }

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

    private void OnBackRequested(object? sender, RoutedEventArgs e)
    {
        if (_sheetOverlay.IsVisible)
        {
            CloseSheet();
            e.Handled = true;
            return;
        }

        // Спека 37: «Назад» возвращает в предыдущее окно вплоть до главного, а не сворачивает игру.
        if (DataContext is MainViewModel viewModel && viewModel.GoBack())
        {
            e.Handled = true;
        }
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            if (_sheetOverlay.IsVisible)
            {
                CloseSheet();
                e.Handled = true;
                return;
            }

            if (DataContext is MainViewModel escapeViewModel)
            {
                if (escapeViewModel.IsArenaOpen && escapeViewModel.ClearSelectionIfAny())
                {
                    e.Handled = true;
                    return;
                }

                if (escapeViewModel.GoBack())
                {
                    e.Handled = true;
                }
            }

            return;
        }

        if (e.Key == Key.Left && e.KeyModifiers.HasFlag(KeyModifiers.Alt) && DataContext is MainViewModel backViewModel)
        {
            if (_sheetOverlay.IsVisible)
            {
                CloseSheet();
                e.Handled = true;
                return;
            }

            if (backViewModel.GoBack())
            {
                e.Handled = true;
            }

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
        FitBoardIntoHost(_screenWidth, _screenHeight);
    }

    private void ApplyLayout(double width, double height)
    {
        if (width <= 0 || height <= 0)
        {
            return;
        }

        _screenWidth = width;
        _screenHeight = height;
        var wide = GameLayout.IsWide(width, height);
        var shortLandscape = GameLayout.IsShortLandscape(width, height);
        if (wide != _wide || shortLandscape != _shortLandscape)
        {
            _wide = wide;
            _shortLandscape = shortLandscape;
            if (wide && shortLandscape)
            {
                ArrangeShortLandscape();
            }
            else if (wide)
            {
                ArrangeWide();
            }
            else
            {
                ArrangePortrait();
            }
        }

        ArrangeSheet(wide, shortLandscape);
        _sheetCard.MaxHeight = wide
            ? Math.Max(120, height - (2 * (shortLandscape ? SheetShortMargin : SheetWideMargin)))
            : Math.Max(120, height * SheetHeightShare);
        if (_hostSize.Width <= 0 || _hostSize.Height <= 0)
        {
            var (areaWidth, areaHeight) = GameLayout.ArenaBoardArea(width, height, wide);
            _hostSize = new Size(areaWidth, areaHeight);
        }

        FitBoardIntoHost(width, height);
    }

    private void ArrangePortrait()
    {
        ResetTopBarLayout();
        ResetPlatesLayout();
        ArrangeOverlays(rowSpan: 4, columnSpan: 2);
        SetColorDrawCompact(false);
        Place(_topBar, row: 0, column: 0, columnSpan: 2);
        // Нижний блок фиксированной высоты (журнал + док), доска — в звёздной строке по центру:
        // смена подсказок и кнопок не двигает и не масштабирует поле.
        _arena.RowDefinitions = new RowDefinitions(
            $"{GameLayout.PortraitTopBarHeight:0.##},{GameLayout.ArenaPlatesHeight:0.##},*,Auto");
        _arena.ColumnDefinitions = new ColumnDefinitions("*,0");
        _arenaTitle.IsVisible = true;
        _railHint.IsVisible = false;
        Place(_resultCard, row: 3, column: 0, columnSpan: 2);

        Place(_plates, row: 1, column: 0, columnSpan: 2);
        _plates.Margin = new Thickness(PlateSideMargin, PlateVerticalMargin);
        _plates.MaxWidth = double.PositiveInfinity;
        _plates.HorizontalAlignment = HorizontalAlignment.Stretch;

        Place(_boardHost, row: 2, column: 0, columnSpan: 2);
        _boardHost.Margin = new Thickness(GameLayout.PortraitBoardSideMargin, GameLayout.PortraitBoardTopMargin, GameLayout.PortraitBoardSideMargin, 0);
        _boardHost.Padding = new Thickness(0);
        Place(_rail, row: 3, column: 0, columnSpan: 2);
        var moveLogHeight = GameLayout.PortraitMoveLogHeight(_screenWidth, _screenHeight);
        _rail.RowDefinitions = new RowDefinitions(
            $"{moveLogHeight:0.##},{GameLayout.PortraitActionDockHeight:0.##}");
        _rail.HorizontalAlignment = HorizontalAlignment.Stretch;
        _rail.VerticalAlignment = VerticalAlignment.Stretch;
        _rail.Margin = new Thickness(GameLayout.PortraitRailMargin);
        _moveLogCard.IsVisible = true;
        _moveLogCard.Margin = new Thickness(0, 0, 0, GameLayout.PortraitMoveLogGap);
        _actionBar.HorizontalAlignment = HorizontalAlignment.Stretch;
        _actionBar.VerticalAlignment = VerticalAlignment.Stretch;
        _actionBar.Margin = new Thickness(0);
        _actionBar.Padding = new Thickness(12, 10);
        _actionStack.Orientation = Orientation.Vertical;
        _actionStack.Spacing = 8;
        // Док всегда занимает фиксированную высоту: содержимое центрируется, поле и журнал не сдвигаются.
        _actionStack.VerticalAlignment = VerticalAlignment.Center;
        // Второстепенные кнопки в одну строку равной ширины: одна кнопка занимает всю ширину, две — по половине.
        _secondaryActions.Rows = 1;
        _secondaryActions.Columns = 0;
        SetSecondaryHeight(SecondaryActionHeight);
        _primaryActionButton.Height = PrimaryActionMobileHeight;
    }

    private void ArrangeWide()
    {
        ResetTopBarLayout();
        ResetPlatesLayout();
        ArrangeOverlays(rowSpan: 2, columnSpan: 2);
        SetColorDrawCompact(false);
        Place(_topBar, row: 0, column: 0, columnSpan: 2);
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
        _boardHost.Margin = new Thickness(0);
        _boardHost.Padding = new Thickness(WideBoardHostPadding);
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
        _actionBar.Padding = new Thickness(10, 8);
        _actionStack.Orientation = Orientation.Vertical;
        _actionStack.VerticalAlignment = VerticalAlignment.Top;
        _actionStack.Spacing = 8;
        // В правой полосе 200 dp второстепенные кнопки идут столбцом во всю ширину.
        _secondaryActions.Columns = 1;
        _secondaryActions.Rows = 0;
        SetSecondaryHeight(SecondaryActionHeight);
        SetSecondaryDensity(15);
        _primaryActionButton.Height = 48;
        _primaryActionButton.FontSize = 17;
    }

    /// <summary>
    /// Телефон в горизонтальной ориентации: доска занимает всю высоту экрана по центру,
    /// а минимальные элементы управления стоят в боковых полосах — иконки слева, плашки и действия справа.
    /// </summary>
    private void ArrangeShortLandscape()
    {
        ResetTopBarLayout();
        ResetPlatesLayout();
        ArrangeOverlays(rowSpan: 1, columnSpan: 3);
        SetColorDrawCompact(true);
        _arena.RowDefinitions = new RowDefinitions("*");
        _arena.ColumnDefinitions = new ColumnDefinitions("56,*,196");
        _arenaTitle.IsVisible = false;
        _railHint.IsVisible = true;
        Place(_resultCard, row: 0, column: 0, columnSpan: 3);

        // Левая полоса: только иконки — дом сверху, подробности и настройки снизу.
        _topBar.RowDefinitions = new RowDefinitions("Auto,*,Auto,Auto");
        _topBar.ColumnDefinitions = new ColumnDefinitions("*");
        _topBar.Margin = new Thickness(4);
        Place(_topBar, row: 0, column: 0, columnSpan: 1);
        Grid.SetRow(_homeButton, 0);
        Grid.SetColumn(_homeButton, 0);
        Grid.SetRow(_detailsButton, 2);
        Grid.SetColumn(_detailsButton, 0);
        Grid.SetRow(_settingsButton, 3);
        Grid.SetColumn(_settingsButton, 0);

        // Правая полоса: компактные плашки сверху и док действий снизу.
        _plates.ColumnDefinitions = new ColumnDefinitions("*");
        _plates.RowDefinitions = new RowDefinitions("Auto,Auto");
        _plates.RowSpacing = 6;
        _plates.ColumnSpacing = 0;
        _plates.Classes.Add("dense");
        Grid.SetRow(_humanPlate, 0);
        Grid.SetColumn(_humanPlate, 0);
        Grid.SetRow(_opponentPlate, 1);
        Grid.SetColumn(_opponentPlate, 0);
        _plates.Margin = new Thickness(8, 8, 8, 0);
        _plates.MaxWidth = double.PositiveInfinity;
        _plates.HorizontalAlignment = HorizontalAlignment.Stretch;
        _plates.VerticalAlignment = VerticalAlignment.Top;
        Place(_plates, row: 0, column: 2, columnSpan: 1);

        Place(_boardHost, row: 0, column: 1, columnSpan: 1);
        _boardHost.Margin = new Thickness(0, 4, 0, 4);
        _boardHost.Padding = new Thickness(0);

        Place(_rail, row: 0, column: 2, columnSpan: 1);
        _rail.RowDefinitions = new RowDefinitions("*,Auto");
        _rail.HorizontalAlignment = HorizontalAlignment.Stretch;
        _rail.VerticalAlignment = VerticalAlignment.Stretch;
        _rail.Margin = new Thickness(8, 0, 8, 8);
        _moveLogCard.IsVisible = false;
        _actionBar.HorizontalAlignment = HorizontalAlignment.Stretch;
        _actionBar.VerticalAlignment = VerticalAlignment.Bottom;
        _actionBar.Margin = new Thickness(0);
        _actionBar.Padding = new Thickness(8, 6);
        _actionStack.Orientation = Orientation.Vertical;
        _actionStack.VerticalAlignment = VerticalAlignment.Top;
        _actionStack.Spacing = 6;
        _secondaryActions.Columns = 1;
        _secondaryActions.Rows = 0;
        SetSecondaryHeight(SecondaryActionShortHeight);
        SetSecondaryDensity(13);
        _primaryActionButton.Height = PrimaryActionShortHeight;
        _primaryActionButton.FontSize = 15;
    }

    private void ArrangeOverlays(int rowSpan, int columnSpan)
    {
        Grid.SetRowSpan(_colorDrawOverlay, rowSpan);
        Grid.SetColumnSpan(_colorDrawOverlay, columnSpan);
        Grid.SetRowSpan(_networkLostOverlay, rowSpan);
        Grid.SetColumnSpan(_networkLostOverlay, columnSpan);
    }

    /// <summary>В горизонтальной арене карточка розыгрыша цвета компактная: помещается в невысокий экран целиком.</summary>
    private void SetColorDrawCompact(bool compact)
    {
        _colorDrawCard.Padding = compact ? new Thickness(16, 10) : new Thickness(22, 18);
        _colorDrawCard.MaxWidth = compact ? 520 : 420;
        _colorDrawStack.Spacing = compact ? 6 : 12;
        _colorDrawHeading.FontSize = compact ? 19 : 24;
        _colorDrawHint.IsVisible = !compact;
        var dieSize = compact ? 58 : 76;
        _colorDrawOpponentDie.Width = _colorDrawOpponentDie.Height = dieSize;
        _colorDrawHumanDie.Width = _colorDrawHumanDie.Height = dieSize;
        var dieFont = compact ? 30 : 42;
        _colorDrawOpponentDieText.FontSize = dieFont;
        _colorDrawHumanDieText.FontSize = dieFont;
        _colorDrawLabels.IsVisible = !compact;
        _colorDrawText.FontSize = compact ? 13 : 15;
        _colorDrawText.MinHeight = compact ? 28 : 44;
        _colorDrawNextButton.Height = compact ? 42 : 48;
        _colorDrawNextButton.FontSize = compact ? 15 : 17;
    }

    private void ResetTopBarLayout()
    {
        _topBar.RowDefinitions = new RowDefinitions("*");
        _topBar.ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto");
        _topBar.Margin = new Thickness(4, 4, 4, 0);
        Grid.SetRow(_homeButton, 0);
        Grid.SetColumn(_homeButton, 0);
        Grid.SetRow(_detailsButton, 0);
        Grid.SetColumn(_detailsButton, 2);
        Grid.SetRow(_settingsButton, 0);
        Grid.SetColumn(_settingsButton, 3);
    }

    private void ResetPlatesLayout()
    {
        _plates.Classes.Remove("dense");
        _plates.ColumnDefinitions = new ColumnDefinitions("*,*");
        _plates.RowDefinitions = new RowDefinitions("*");
        _plates.ColumnSpacing = 8;
        _plates.RowSpacing = 0;
        Grid.SetRow(_humanPlate, 0);
        Grid.SetColumn(_humanPlate, 0);
        Grid.SetRow(_opponentPlate, 0);
        Grid.SetColumn(_opponentPlate, 1);
        _plates.VerticalAlignment = VerticalAlignment.Stretch;
    }

    private void SetSecondaryHeight(double height)
    {
        foreach (var child in _secondaryActions.Children)
        {
            if (child is Button button)
            {
                button.Height = height;
            }
        }
    }

    private void SetSecondaryDensity(double fontSize)
    {
        foreach (var child in _secondaryActions.Children)
        {
            if (child is Button button)
            {
                button.FontSize = fontSize;
                button.Padding = new Thickness(fontSize >= 15 ? 8 : 4, 0);
            }
        }
    }

    private void ArrangeSheet(bool wide, bool shortLandscape)
    {
        if (wide && shortLandscape)
        {
            // Телефон в горизонтальной арене (спека 37): компактная боковая карточка справа, не на весь экран.
            _sheetCard.HorizontalAlignment = HorizontalAlignment.Right;
            _sheetCard.VerticalAlignment = VerticalAlignment.Center;
            _sheetCard.Width = Math.Min(SheetShortWidth, Math.Max(280, _screenWidth * 0.45));
            _sheetCard.MaxWidth = double.PositiveInfinity;
            _sheetCard.Margin = new Thickness(0, SheetShortMargin, SheetShortMargin, SheetShortMargin);
            _sheetCard.CornerRadius = new CornerRadius(SheetCornerRadius);
        }
        else if (wide)
        {
            // Широкий экран (Desktop): компактная карточка справа по центру с отступами.
            _sheetCard.HorizontalAlignment = HorizontalAlignment.Right;
            _sheetCard.VerticalAlignment = VerticalAlignment.Center;
            _sheetCard.Width = GameLayout.SheetWidth;
            _sheetCard.MaxWidth = double.PositiveInfinity;
            _sheetCard.Margin = new Thickness(0, SheetWideMargin, SheetWideMargin, SheetWideMargin);
            _sheetCard.CornerRadius = new CornerRadius(SheetCornerRadius);
        }
        else
        {
            // Портрет: компактный нижний лист по центру, не больше 62 % высоты экрана.
            _sheetCard.HorizontalAlignment = HorizontalAlignment.Center;
            _sheetCard.VerticalAlignment = VerticalAlignment.Bottom;
            _sheetCard.Width = double.NaN;
            _sheetCard.MaxWidth = SheetMaxWidthPortrait;
            _sheetCard.Margin = new Thickness(SheetPortraitMargin);
            _sheetCard.CornerRadius = new CornerRadius(SheetCornerRadius);
        }
    }

    private static void Place(Control control, int row, int column, int columnSpan)
    {
        Grid.SetRow(control, row);
        Grid.SetColumn(control, column);
        Grid.SetColumnSpan(control, columnSpan);
    }

    private void FitBoardIntoHost(double width, double height)
    {
        double boardWidth;
        double boardHeight;
        if (_wide == true)
        {
            // Широкая раскладка (Desktop и ландшафт): доска 3:2 вписывается в отведённую ей область.
            var availableWidth = Math.Max(0, _hostSize.Width - _boardHost.Padding.Left - _boardHost.Padding.Right);
            var availableHeight = Math.Max(0, _hostSize.Height - _boardHost.Padding.Top - _boardHost.Padding.Bottom);
            (boardWidth, boardHeight) = GameLayout.FitBoard(availableWidth, availableHeight);
        }
        else
        {
            // Портрет: горизонтальная доска 3:2 на всю ширину; размер считается от экрана, а не от панели действий.
            (boardWidth, boardHeight) = GameLayout.FitPortraitBoard(width, height);
        }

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
        // На Android голова по этому флагу поворачивает экран в портрет: настройки и подробности — отдельный вертикальный лист.
        (DataContext as MainViewModel)?.SetSheetOpen(true);
    }

    private void CloseSheet()
    {
        _sheetOverlay.IsVisible = false;
        (DataContext as MainViewModel)?.SetSheetOpen(false);
    }

    private void OnSettingsClick(object? sender, RoutedEventArgs e) => OpenSheet(_settingsSheet, SettingsTitle);

    private void OnDetailsClick(object? sender, RoutedEventArgs e) => OpenSheet(_detailsSheet, DetailsTitle);

    private void OnSheetCloseClick(object? sender, RoutedEventArgs e) => CloseSheet();
}
