using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Styling;
using Nardy.App.Controls;
using Nardy.App.ViewModels;
using Nardy.App.Views;

namespace Nardy.App;

/// <summary>Приложение Avalonia. Модель представления создаёт голова через контейнер и передаёт свойством (без service locator).</summary>
public sealed partial class NardyApplication : Application
{
    /// <summary>Главная модель представления; задаётся головой при создании приложения.</summary>
    public MainViewModel? MainViewModel { get; init; }

    /// <inheritdoc />
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <inheritdoc />
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow { DataContext = MainViewModel };
        }
        else if (ApplicationLifetime is ISingleViewApplicationLifetime singleView)
        {
            // Android и другие головы без окна: тот же вид партии единственным видом приложения.
            singleView.MainView = new GameScreen { DataContext = MainViewModel };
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

            // Спека 16, §3: приложение открывается лобби; партию (и первый ход ИИ за Белых) запускает «Играть».
            viewModel.OpenLobby();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void ApplyTheme(MainViewModel viewModel)
    {
        RequestedThemeVariant = viewModel.IsDarkTheme ? ThemeVariant.Dark : ThemeVariant.Light;
        var colors = ThemeBrushes.BrushColors(BoardPalette.For(viewModel.IsDarkTheme));
        foreach (var (key, color) in colors)
        {
            Resources[key] = new SolidColorBrush(color);
        }
    }
}
