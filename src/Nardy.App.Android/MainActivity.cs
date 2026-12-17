using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using Avalonia;
using Avalonia.Android;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Nardy.App.Services;
using Nardy.App.ViewModels;

namespace Nardy.App.Android;

/// <summary>
/// Единственная активность Android-головы (D-012). Контейнер собирается так же, как в Desktop;
/// настройки лежат во внутреннем каталоге приложения. Каркас: не собирался, требует workload android.
/// </summary>
[Activity(Label = "Нарды", MainLauncher = true,
    Theme = "@style/Theme.AppCompat.NoActionBar",
    ScreenOrientation = ScreenOrientation.Landscape,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public sealed class MainActivity : AvaloniaMainActivity
{
    private const string SettingsFile = "settings.json";

    /// <summary>
    /// Создаёт активность. После базовой инициализации включает режим «не гасить экран» на время работы приложения.
    /// </summary>
    /// <param name="savedInstanceState">Сохранённое состояние активности.</param>
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        // Нарды — горизонтальная игра: экран всегда в ландшафте, независимо от поворота устройства.
        RequestedOrientation = ScreenOrientation.Landscape;
        // Экран не должен гаснуть во время партии: флаг окна действует, пока активность на экране.
        Window?.AddFlags(WindowManagerFlags.KeepScreenOn);
    }

    /// <inheritdoc />
    protected override AppBuilder CreateAppBuilder()
    {
        var settingsPath = Path.Combine(FilesDir!.AbsolutePath, SettingsFile);
        var provider = AppComposition.Build(services =>
            services.AddSingleton<ISettingsStore>(sp =>
                new SettingsStore(settingsPath, sp.GetRequiredService<ILogger<SettingsStore>>())));
        return AppComposition.CreateAppBuilder(provider).UseAndroid();
    }
}
