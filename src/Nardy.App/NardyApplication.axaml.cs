using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Styling;
using Nardy.App.Controls;
using Nardy.App.Services;
using Nardy.App.ViewModels;
using Nardy.App.Views;

namespace Nardy.App;

/// <summary>Приложение Avalonia. Модель представления создаёт голова через контейнер и передаёт свойством (без service locator).</summary>
public sealed partial class NardyApplication : Application
{
    private const int ScreenProbeOffset = 20;
    private Control? _singleView;

    /// <summary>Текущий цвет системных панелей Android (фон окна активной темы).</summary>
    public static Color CurrentSystemBarColor { get; private set; } = Color.FromRgb(0x15, 0x17, 0x1C);

    /// <summary>Главная модель представления; задаётся головой при создании приложения.</summary>
    public MainViewModel? MainViewModel { get; init; }

    /// <summary>Хранилище положения окна Desktop (спека 21, §4); <see langword="null"/> — окно по умолчанию.</summary>
    public IWindowPlacementStore? WindowPlacementStore { get; init; }

    /// <inheritdoc />
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <inheritdoc />
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var window = new MainWindow { DataContext = MainViewModel };
            desktop.MainWindow = window;
            AttachWindowPlacement(window);
        }
        else if (ApplicationLifetime is ISingleViewApplicationLifetime singleView)
        {
            // Android и другие головы без окна: тот же вид партии единственным видом приложения.
            _singleView = new GameScreen { DataContext = MainViewModel };
            singleView.MainView = _singleView;
        }

        if (MainViewModel is { } viewModel)
        {
            ApplyTheme(viewModel);
            viewModel.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(MainViewModel.IsDarkTheme))
                {
                    ApplyTheme(viewModel);
                }
            };

            // Спека 24: приложение открывается главным экраном с выбором режима; настройку и партию открывает карточка.
            viewModel.OpenHome();
            // Спека 26: тихая проверка обновлений при запуске; ошибки не показываются, только журнал.
            _ = viewModel.CheckUpdatesOnStartAsync();
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>Восстанавливает положение окна при запуске и сохраняет его при закрытии (спека 21, §4).</summary>
    private void AttachWindowPlacement(Window window)
    {
        if (WindowPlacementStore is not { } store)
        {
            return;
        }

        WindowPlacement? lastNormal = null;
        var loaded = store.Load();
        var screen = loaded.IsSuccess ? FindScreen(window, loaded.Value) : null;
        if (loaded.IsSuccess && screen is not null)
        {
            var area = screen.WorkingArea;
            var scaling = screen.Scaling > 0 ? screen.Scaling : 1;
            var fitted = loaded.Value.Fit(area.X, area.Y, area.Width, area.Height, scaling);
            lastNormal = fitted with { Maximized = false };
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Position = new PixelPoint((int)Math.Round(fitted.Left), (int)Math.Round(fitted.Top));
            window.Width = fitted.Width;
            window.Height = fitted.Height;
            if (fitted.Maximized)
            {
                window.WindowState = WindowState.Maximized;
            }
        }

        void RememberNormal()
        {
            if (window.WindowState == WindowState.Normal)
            {
                lastNormal = new WindowPlacement(window.Position.X, window.Position.Y, window.Width, window.Height, Maximized: false);
            }
        }

        window.Resized += (_, _) => RememberNormal();
        window.PositionChanged += (_, _) => RememberNormal();
        window.Closing += (_, _) =>
        {
            var normal = window.WindowState == WindowState.Normal || lastNormal is null
                ? new WindowPlacement(window.Position.X, window.Position.Y, window.Width, window.Height, Maximized: false)
                : lastNormal;
            store.Save(normal with { Maximized = window.WindowState == WindowState.Maximized });
        };
    }

    /// <summary>Экран, на котором стояло окно: по сохранённой точке; иначе основной, иначе первый из списка.</summary>
    private static Screen? FindScreen(Window window, WindowPlacement saved)
    {
        var screens = window.Screens;
        if (double.IsFinite(saved.Left) && double.IsFinite(saved.Top))
        {
            var x = (int)Math.Round(saved.Left) + ScreenProbeOffset;
            var y = (int)Math.Round(saved.Top) + ScreenProbeOffset;
            foreach (var candidate in screens.All)
            {
                var bounds = candidate.Bounds;
                if (x >= bounds.X && x < bounds.X + bounds.Width && y >= bounds.Y && y < bounds.Y + bounds.Height)
                {
                    return candidate;
                }
            }
        }

        return screens.Primary ?? screens.All.FirstOrDefault();
    }

    private void ApplyTheme(MainViewModel viewModel)
    {
        RequestedThemeVariant = viewModel.IsDarkTheme ? ThemeVariant.Dark : ThemeVariant.Light;
        var palette = BoardPalette.For(viewModel.IsDarkTheme);
        var colors = ThemeBrushes.BrushColors(palette);
        foreach (var (key, color) in colors)
        {
            Resources[key] = new SolidColorBrush(color);
        }

        // Android: системные панели (статус-бар и навигация) красятся в фон окна, чтобы не оставалось белой полосы.
        var systemBarColor = ThemeBrushes.ToColor(palette.WindowBackground);
        CurrentSystemBarColor = systemBarColor;
        if (_singleView is not null)
        {
            TopLevel.SetSystemBarColor(_singleView, new SolidColorBrush(systemBarColor));
        }
    }
}
