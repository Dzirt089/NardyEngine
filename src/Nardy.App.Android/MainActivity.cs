using System.ComponentModel;
using Android.App;
using Android.Content.PM;
using Android.Content.Res;
using Android.Net.Wifi;
using Android.OS;
using Android.Util;
using Android.Views;
using AndroidX.Core.View;
using Avalonia;
using Avalonia.Android;
using Avalonia.Controls;
using Avalonia.Controls.Platform;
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
/// После фона активность пересоздаётся (D-040): так новый EGL-таргет получает актуальный ANativeWindow.
/// </summary>
[Activity(Label = "Нарды", MainLauncher = true,
    LaunchMode = LaunchMode.SingleInstance,
    Theme = "@style/Theme.AppCompat.NoActionBar",
    ScreenOrientation = global::Android.Content.PM.ScreenOrientation.Portrait,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode
        | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density
        | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.Navigation
        | ConfigChanges.LayoutDirection | ConfigChanges.FontScale | ConfigChanges.Locale
        | ConfigChanges.Touchscreen)]
public sealed class MainActivity : AvaloniaMainActivity
{
    private const string SettingsFile = "settings.json";
    private const string HistoryFile = "history.json";
    private const string LogsFolder = "logs";
    private const string LogTag = "Nardy";
    // Пересозданная активность не получает модель представления через CreateAppBuilder — держим общую ссылку.
    private static MainViewModel? s_viewModel;
    private static MainActivity? s_currentActivity;
    private WifiManager.MulticastLock? _multicastLock;
    private bool _wasStopped;

    /// <summary>
    /// Создаёт активность. После базовой инициализации включает режим «не гасить экран» на время работы приложения
    /// и удерживает MulticastLock для UDP-поиска комнат в Wi-Fi (спека 26).
    /// </summary>
    /// <param name="savedInstanceState">Сохранённое состояние активности.</param>
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        s_currentActivity = this;
        _wasStopped = false;
        base.OnCreate(savedInstanceState);
        // Меню и лобби вертикальные; арена с доской — горизонтальная (D-038). Активность не пересоздаётся
        // на поворот (ConfigurationChanges), Avalonia получает новый размер и перестраивает раскладку.
        if (s_viewModel is not null)
        {
            s_viewModel.PropertyChanged += OnViewModelPropertyChanged;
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
    protected override void OnStop()
    {
        _wasStopped = true;
        base.OnStop();
    }

    /// <inheritdoc />
    protected override void OnResume()
    {
        base.OnResume();
        if (_wasStopped && !IsFinishing && !IsChangingConfigurations)
        {
            _wasStopped = false;
            // Обход бага Avalonia 11.3 Android (issue #18995/#21816): после фона SurfaceView получает новый
            // ANativeWindow, а EGL-таргет помнит старый handle и пересоздаёт поверхность каждый кадр до падения
            // decStrong. Пересоздание активности даёт новый TopLevelImpl с актуальным handle; партия живёт в
            // MainViewModel и переживает пересоздание вида.
            Recreate();
            return;
        }

        RestoreFullscreen();
    }

    /// <inheritdoc />
    public override void OnWindowFocusChanged(bool hasFocus)
    {
        base.OnWindowFocusChanged(hasFocus);
        if (hasFocus)
        {
            // После шторки уведомлений, диалога или разблокировки системные панели снова видны — скрываем.
            RestoreFullscreen();
        }
    }

    /// <inheritdoc />
    protected override void OnDestroy()
    {
        if (s_viewModel is not null)
        {
            s_viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        }

        if (ReferenceEquals(s_currentActivity, this))
        {
            s_currentActivity = null;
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
        RestoreFullscreen();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.IsArenaOpen) or nameof(MainViewModel.IsSheetOpen))
        {
            RunOnUiThread(ApplyOrientation);
        }
    }

    /// <summary>Арена с доской и её шторки «Настройки»/«Подробности» — горизонтальные на полный экран; меню и лобби — вертикальные.</summary>
    private bool IsGameLandscape() => s_viewModel is { IsArenaOpen: true };

    private void RestoreFullscreen()
    {
        ApplySystemBarColor();
        ApplyFullscreen(IsGameLandscape());
    }

    private void ApplyOrientation()
    {
        if (s_viewModel is null)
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
        var window = Window;
        var decor = window?.DecorView;
        if (window is null || decor is null)
        {
            return;
        }

        // Устаревшие SystemUiFlags не годятся: Avalonia при показе вида (в том числе пересозданного)
        // вызывает AndroidInsetsManager.ApplyStatusBarState() → WindowInsetsControllerCompat.Show(systemBars),
        // и запрошенная видимость панелей перебивает флаги, а повторная установка тех же флагов — no-op.
        // Синхронизируем состояние с самим AndroidInsetsManager: тогда его повторные применения
        // в OnResume/OnVisibilityChanged скрывают панели, а не показывают их.
        WindowCompat.SetDecorFitsSystemWindows(window, !fullscreen);
        var controller = WindowCompat.GetInsetsController(window, decor);
        var insets = TryGetAvaloniaInsetsManager(decor);
        if (insets is not null)
        {
            insets.IsSystemBarVisible = !fullscreen;
        }
        else if (controller is not null)
        {
            var bars = WindowInsetsCompat.Type.StatusBars() | WindowInsetsCompat.Type.NavigationBars();
            if (fullscreen)
            {
                controller.Hide(bars);
            }
            else
            {
                controller.Show(bars);
            }
        }

        if (controller is not null)
        {
            controller.SystemBarsBehavior = fullscreen
                ? WindowInsetsControllerCompat.BehaviorShowTransientBarsBySwipe
                : WindowInsetsControllerCompat.BehaviorDefault;
        }
    }

    private static IInsetsManager? TryGetAvaloniaInsetsManager(View decor)
    {
        var avaloniaView = FindAvaloniaView(decor);
        var topLevel = TopLevel.GetTopLevel(avaloniaView?.Content as Visual);
        return topLevel?.InsetsManager;
    }

    private static AvaloniaView? FindAvaloniaView(View? view)
    {
        switch (view)
        {
            case AvaloniaView avaloniaView:
                return avaloniaView;
            case ViewGroup group:
                for (var i = 0; i < group.ChildCount; i++)
                {
                    if (FindAvaloniaView(group.GetChildAt(i)) is { } found)
                    {
                        return found;
                    }
                }

                break;
        }

        return null;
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
            services.AddSingleton<ILinkSharer>(_ => new AndroidLinkSharer(ApplicationContext!, () => s_currentActivity));
        });
        return AppComposition.CreateAppBuilder(provider, viewModel => s_viewModel = viewModel).UseAndroid();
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
