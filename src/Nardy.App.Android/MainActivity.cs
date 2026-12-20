using Android.App;
using Android.Content.PM;
using Android.Net.Wifi;
using Android.OS;
using Android.Util;
using Android.Views;
using Avalonia;
using Avalonia.Android;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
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
/// журнал пишется в файл (D-011). Ориентация по датчику (D-018): портрет — доска на всю ширину
/// и панель под ней, ландшафт — доска слева и узкая панель справа.
/// </summary>
[Activity(Label = "Нарды", MainLauncher = true,
    Theme = "@style/Theme.AppCompat.NoActionBar",
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public sealed class MainActivity : AvaloniaMainActivity
{
    private const string SettingsFile = "settings.json";
    private const string HistoryFile = "history.json";
    private const string LogsFolder = "logs";
    private const string LogTag = "Nardy";
    private WifiManager.MulticastLock? _multicastLock;

    /// <summary>
    /// Создаёт активность. После базовой инициализации включает режим «не гасить экран» на время работы приложения
    /// и удерживает MulticastLock для UDP-поиска комнат в Wi-Fi (спека 26).
    /// </summary>
    /// <param name="savedInstanceState">Сохранённое состояние активности.</param>
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        // Ориентация не задаётся: обе раскладки (портрет и ландшафт) полноценны, экран следует датчику.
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
        if (_multicastLock?.IsHeld == true)
        {
            _multicastLock.Release();
        }

        _multicastLock?.Dispose();
        _multicastLock = null;
        base.OnDestroy();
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
        });
        return AppComposition.CreateAppBuilder(provider).UseAndroid();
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
