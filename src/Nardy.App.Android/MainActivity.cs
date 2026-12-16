using Android.App;
using Android.Content.PM;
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
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public sealed class MainActivity : AvaloniaMainActivity
{
    private const string SettingsFile = "settings.json";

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
