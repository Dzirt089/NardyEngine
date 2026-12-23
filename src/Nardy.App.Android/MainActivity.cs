using System.ComponentModel;
using Android.App;
using Android.Content.PM;
using Android.Content.Res;
using Android.Net.Wifi;
using Android.OS;
using Android.Util;
using Android.Views;
using Avalonia;
using Avalonia.Android;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Nardy.App;
using Nardy.App.Android.Logging;
using Nardy.App.Android.Services;
using Nardy.App.Android.Updates;
using Nardy.App.Services;
using Nardy.App.Services.Updates;
using Nardy.App.ViewModels;

namespace Nardy.App.Android;

/// <summary>
/// Единственная активность Android-головы (D-012). Контейнер собирается так же, как в Desktop;
/// настройки лежат во внутреннем каталоге приложения, модели коротких нард — ассетами APK (D-017),
/// журнал пишется в файл (D-011). Меню, лобби и шторки остаются вертикальными, а арена с доской
/// переключается в горизонтальную ориентацию (SensorLandscape, D-038) с полноэкранной доской.
/// </summary>
[Activity(Label = "Нарды", MainLauncher = true,
    Theme = "@style/Theme.AppCompat.NoActionBar",
    ScreenOrientation = global::Android.Content.PM.ScreenOrientation.Portrait,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public sealed class MainActivity : AvaloniaMainActivity
{
    private const string SettingsFile = "settings.json";
    private const string HistoryFile = "history.json";
    private const string LogsFolder = "logs";
    private const string LogTag = "Nardy";
    private WifiManager.MulticastLock? _multicastLock;
    private MainViewModel? _viewModel;

    /// <summary>
    /// Создаёт активность. После базовой инициализации включает режим «не гасить экран» на время работы приложения
    /// и удерживает MulticastLock для UDP-поиска комнат в Wi-Fi (спека 26).
    /// </summary>
    /// <param name="savedInstanceState">Сохранённое состояние активности.</param>
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        // Меню и лобби вертикальные; арена с доской — горизонтальная (D-038). Активность не пересоздаётся
        // на поворот (ConfigurationChanges), Avalonia получает новый размер и перестраивает раскладку.
        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        }

        ApplyOrientation();
        ApplySystemBarColor();
        // Экран не должен гаснуть во время партии: флаг окна действует, пока активность на экране.
        Window?.AddFlags(WindowManagerFlags.KeepScreenOn);
        try
        {
            var wifi = (WifiManager?)GetSystemService(WifiService);
            _multicastLock = wifi?.CreateMulticastLock("nardy-wifi");
            _multicastLock?.SetReferenceCounted(false);
            _multicastLock?.Acquire();
        }
        catch (Java.Lang.SecurityException ex)
        {
            Log.Warn(LogTag, "MulticastLock недоступен: " + ex.Message);
        }
    }

    /// <inheritdoc />
    protected override void OnDestroy()
    {
        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        }

        if (_multicastLock?.IsHeld == true)
        {
            _multicastLock.Release();
        }

        _multicastLock?.Dispose();
        _multicastLock = null;
        base.OnDestroy();
    }

    /// <inheritdoc />
    public override void OnConfigurationChanged(Configuration newConfig)
    {
        base.OnConfigurationChanged(newConfig);
        // Системная навигационная панель при повороте сбрасывает цвет и режим полного экрана — возвращаем состояние.
        ApplySystemBarColor();
        ApplyFullscreen(IsGameLandscape());
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.IsArenaOpen) or nameof(MainViewModel.IsSheetOpen))
        {
            RunOnUiThread(ApplyOrientation);
        }
    }

    /// <summary>Арена с доской и её шторки «Настройки»/«Подробности» — горизонтальные на полный экран; меню и лобби — вертикальные.</summary>
    private bool IsGameLandscape() => _viewModel is { IsArenaOpen: true };

    private void ApplyOrientation()
    {
        if (_viewModel is null)
        {
            return;
        }

        var landscape = IsGameLandscape();
        var target = landscape
            ? global::Android.Content.PM.ScreenOrientation.SensorLandscape
            : global::Android.Content.PM.ScreenOrientation.Portrait;
        if (RequestedOrientation != target)
        {
            RequestedOrientation = target;
        }

        ApplyFullscreen(landscape);
    }

    /// <summary>
    /// Полноэкранная арена: скрываем статус-бар и навигационную панель (иммерсивно, свайп от края возвращает их).
    /// В меню и лобби системные панели видны как обычно.
    /// </summary>
    private void ApplyFullscreen(bool fullscreen)
    {
        var decor = Window?.DecorView;
        if (decor is null)
        {
            return;
        }

        // Флаги SystemUiFlags устарели в API 30, но по-прежнему работают на всех версиях Android 24+;
        // один путь без ветвлений надёжнее для разных прошивок (Huawei EMUI и др.).
#pragma warning disable CA1422
        decor.SystemUiFlags = fullscreen
            ? SystemUiFlags.LayoutStable
              | SystemUiFlags.LayoutHideNavigation
              | SystemUiFlags.LayoutFullscreen
              | SystemUiFlags.HideNavigation
              | SystemUiFlags.Fullscreen
              | SystemUiFlags.ImmersiveSticky
            : SystemUiFlags.Visible;
#pragma warning restore CA1422
    }

    private void ApplySystemBarColor()
    {
        if (Window is null)
        {
            return;
        }

        var color = NardyApplication.CurrentSystemBarColor;
        var androidColor = global::Android.Graphics.Color.Argb(255, color.R, color.G, color.B);
        Window.SetStatusBarColor(androidColor);
        Window.SetNavigationBarColor(androidColor);
        // Область системной навигационной панели в ландшафте не входит в поверхность Avalonia:
        // красим фон окна в цвет темы, чтобы не оставалось белой полосы.
        Window.SetBackgroundDrawable(new global::Android.Graphics.Drawables.ColorDrawable(androidColor));
    }

    /// <inheritdoc />
    protected override AppBuilder CreateAppBuilder()
    {
        var dataDirectory = FilesDir!.AbsolutePath;
        var settingsPath = Path.Combine(dataDirectory, SettingsFile);
        var fileLogger = new FileLoggerProvider(Path.Combine(dataDirectory, LogsFolder), TimeProvider.System, LogLevel.Information);
        // Журнал сбоев (спека 22, §2): основной каталог — files, запасной — кэш приложения.
        var crashLog = new CrashLog(new[] { dataDirectory, CacheDir!.AbsolutePath }, TimeProvider.System);
        var provider = AppComposition.Build(services =>
        {
            services.AddLogging(builder =>
            {
                builder.AddProvider(fileLogger);
                builder.AddProvider(new CrashLogLogger(crashLog));
            });
            services.AddSingleton<ISettingsStore>(sp =>
                new SettingsStore(settingsPath, sp.GetRequiredService<ILogger<SettingsStore>>()));
            services.AddSingleton<IGameHistoryStore>(sp =>
                new GameHistoryStore(Path.Combine(dataDirectory, HistoryFile), sp.GetRequiredService<ILogger<GameHistoryStore>>()));
            services.AddSingleton<IEvaluatorProvider>(sp =>
                AndroidEvaluatorSetup.Create(OpenAsset, sp.GetRequiredService<ILoggerFactory>().CreateLogger("EvaluatorSetup")));
            services.AddSingleton<IGameFeedback>(sp =>
                new AndroidFeedback(ApplicationContext!, sp.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(AndroidFeedback))));
            services.AddSingleton<IPlayerNameProvider, AndroidPlayerNameProvider>();
            services.AddSingleton<ILocalAddressProvider>(_ => new AndroidLocalAddressProvider(ApplicationContext!));
            services.AddSingleton<IUpdateInstaller>(_ => new AndroidUpdateInstaller(ApplicationContext!));
            services.AddSingleton<ILinkSharer>(_ => new AndroidLinkSharer(ApplicationContext!, () => this));
        });
        return AppComposition.CreateAppBuilder(provider, viewModel => _viewModel = viewModel).UseAndroid();
    }

    private Stream? OpenAsset(string name)
    {
        try
        {
            return Assets?.Open(name);
        }
        catch (Java.IO.FileNotFoundException)
        {
            return null;
        }
        catch (Java.IO.IOException)
        {
            return null;
        }
    }
}
