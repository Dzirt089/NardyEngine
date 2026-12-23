using Avalonia;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Nardy.App.Services;
using Nardy.App.Services.Network;
using Nardy.App.Services.Updates;
using Nardy.App.ViewModels;

namespace Nardy.App;

/// <summary>
/// Корень композиции: регистрирует сервисы и модели представления (D-009, D-011). Голова передаёт <c>configure</c>,
/// чтобы подставить своё (оценщик из модели, файл настроек, провайдер журнала, тестовый диспетчер); всё, что она не задала,
/// берётся по умолчанию. Зависимости приходят конструкторами, IServiceProvider в модели представления и Views не передаётся.
/// </summary>
public static class AppComposition
{
    /// <summary>Собирает контейнер.</summary>
    /// <param name="configure">Регистрации головы, выполняются раньше значений по умолчанию.</param>
    /// <returns>Готовый контейнер.</returns>
    public static ServiceProvider Build(Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();
        configure?.Invoke(services);

        services.AddLogging();
        services.TryAddSingleton<IEvaluatorProvider>(new EvaluatorProvider(new Dictionary<NardyVariant, IPositionEvaluator>()));
        services.TryAddSingleton<ISettingsStore, MemorySettingsStore>();
        services.TryAddSingleton<IGameHistoryStore, MemoryGameHistoryStore>();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IGameFeedback, NullGameFeedback>();
        services.TryAddSingleton<IWindowPlacementStore, MemoryWindowPlacementStore>();
        services.TryAddSingleton<IRandomFactory, SystemRandomFactory>();
        services.TryAddSingleton<IUiDispatcher, AvaloniaUiDispatcher>();
        services.TryAddSingleton<GameRulesFactory>();
        services.TryAddSingleton<LevelChooser>();
        services.TryAddSingleton<HttpClient>(_ => new HttpClient { Timeout = TimeSpan.FromSeconds(30) });
        services.TryAddSingleton<ILanGameService, LanGameService>();
        services.TryAddSingleton<ILocalAddressProvider, DefaultLocalAddressProvider>();
        services.TryAddSingleton<IPlayerNameProvider, DefaultPlayerNameProvider>();
        services.TryAddSingleton<IUpdateInstaller, NullUpdateInstaller>();
        services.TryAddSingleton<ILinkSharer, NullLinkSharer>();
        services.TryAddSingleton<IUpdateService>(sp =>
        {
            var http = sp.GetRequiredService<HttpClient>();
            return new UpdateService(
                new UpdateChecker(http, UpdateManifest.DefaultUrl, AppVersion.Current, sp.GetRequiredService<ILogger<UpdateChecker>>()),
                new UpdateDownloader(http, sp.GetRequiredService<ILogger<UpdateDownloader>>()),
                sp.GetRequiredService<IUpdateInstaller>(),
                Path.Combine(Path.GetTempPath(), "NardyEngine", "updates"),
                sp.GetRequiredService<ILogger<UpdateService>>());
        });
        services.TryAddTransient<MainViewModel>();

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }

    /// <summary>
    /// Общий для всех голов способ создать приложение: модель представления берётся из контейнера в одном месте.
    /// Голова добавляет платформу (<c>UsePlatformDetect</c>, <c>UseAndroid</c>) и запускает нужный жизненный цикл.
    /// </summary>
    /// <param name="provider">Контейнер, собранный <see cref="Build"/>.</param>
    /// <param name="onViewModel">Необязательный обработчик созданной модели представления (нужен Android-голове для ориентации).</param>
    /// <returns>Построитель приложения без платформы.</returns>
    public static AppBuilder CreateAppBuilder(IServiceProvider provider, Action<MainViewModel>? onViewModel = null)
    {
        ArgumentNullException.ThrowIfNull(provider);
        var viewModel = provider.GetRequiredService<MainViewModel>();
        onViewModel?.Invoke(viewModel);
        var windowPlacement = provider.GetRequiredService<IWindowPlacementStore>();
        return AppBuilder.Configure(() => new NardyApplication { MainViewModel = viewModel, WindowPlacementStore = windowPlacement });
    }
}
