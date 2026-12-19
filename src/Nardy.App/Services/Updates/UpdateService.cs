using Microsoft.Extensions.Logging;

namespace Nardy.App.Services.Updates;

/// <summary>Платформенная установка скачанного обновления.</summary>
public interface IUpdateInstaller
{
    /// <summary>Ключ платформы в манифесте: <c>win-x64</c>, <c>linux-x64</c>, <c>osx-arm64</c>, <c>osx-x64</c>, <c>android</c>.</summary>
    string PlatformKey { get; }

    /// <summary>Запускает установку скачанного файла.</summary>
    /// <param name="filePath">Путь к скачанному установщику/архиву/APK.</param>
    /// <param name="cancellationToken">Отмена.</param>
    /// <returns>Успех или отказ с русским текстом.</returns>
    Task<Result> InstallAsync(string filePath, CancellationToken cancellationToken = default);
}

/// <summary>Заглушка установщика для тестов, smoke и платформ без обновления.</summary>
public sealed class NullUpdateInstaller : IUpdateInstaller
{
    /// <inheritdoc />
    public string PlatformKey => "unknown";

    /// <inheritdoc />
    public Task<Result> InstallAsync(string filePath, CancellationToken cancellationToken = default) =>
        Task.FromResult(Result.Fail("Обновления на этой платформе не поддерживаются."));
}

/// <summary>Сервис обновлений, используемый моделью представления.</summary>
public interface IUpdateService
{
    /// <summary>Ключ текущей платформы в манифесте.</summary>
    string PlatformKey { get; }

    /// <summary>Проверяет наличие новой версии.</summary>
    /// <param name="cancellationToken">Отмена.</param>
    /// <returns>Итог проверки или отказ.</returns>
    Task<Result<UpdateCheck>> CheckAsync(CancellationToken cancellationToken = default);

    /// <summary>Скачивает файл обновления.</summary>
    /// <param name="asset">Файл из манифеста.</param>
    /// <param name="progress">Получатель прогресса.</param>
    /// <param name="cancellationToken">Отмена.</param>
    /// <returns>Путь к файлу или отказ.</returns>
    Task<Result<string>> DownloadAsync(UpdateAsset asset, IProgress<UpdateDownloadProgress>? progress = null, CancellationToken cancellationToken = default);

    /// <summary>Запускает установку скачанного файла.</summary>
    /// <param name="filePath">Путь к файлу.</param>
    /// <param name="cancellationToken">Отмена.</param>
    /// <returns>Успех или отказ.</returns>
    Task<Result> InstallAsync(string filePath, CancellationToken cancellationToken = default);
}

/// <summary>Оркестрирует проверку, загрузку и установку через платформенный установщик.</summary>
public sealed class UpdateService : IUpdateService
{
    private readonly UpdateChecker _checker;
    private readonly UpdateDownloader _downloader;
    private readonly IUpdateInstaller _installer;
    private readonly string _downloadDirectory;
    private readonly ILogger<UpdateService> _logger;

    /// <summary>Создаёт сервис.</summary>
    /// <param name="checker">Проверка манифеста.</param>
    /// <param name="downloader">Загрузчик файлов.</param>
    /// <param name="installer">Платформенный установщик.</param>
    /// <param name="downloadDirectory">Каталог для скачиваемых файлов.</param>
    /// <param name="logger">Журнал.</param>
    public UpdateService(
        UpdateChecker checker,
        UpdateDownloader downloader,
        IUpdateInstaller installer,
        string downloadDirectory,
        ILogger<UpdateService> logger)
    {
        ArgumentNullException.ThrowIfNull(checker);
        ArgumentNullException.ThrowIfNull(downloader);
        ArgumentNullException.ThrowIfNull(installer);
        ArgumentException.ThrowIfNullOrWhiteSpace(downloadDirectory);
        ArgumentNullException.ThrowIfNull(logger);
        _checker = checker;
        _downloader = downloader;
        _installer = installer;
        _downloadDirectory = downloadDirectory;
        _logger = logger;
    }

    /// <inheritdoc />
    public string PlatformKey => _installer.PlatformKey;

    /// <inheritdoc />
    public Task<Result<UpdateCheck>> CheckAsync(CancellationToken cancellationToken = default) =>
        _checker.CheckAsync(cancellationToken);

    /// <inheritdoc />
    public Task<Result<string>> DownloadAsync(UpdateAsset asset, IProgress<UpdateDownloadProgress>? progress = null, CancellationToken cancellationToken = default) =>
        _downloader.DownloadAsync(asset, _downloadDirectory, progress, cancellationToken);

    /// <inheritdoc />
    public async Task<Result> InstallAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            return Fail("Файл обновления не найден.");
        }

        try
        {
            var result = await _installer.InstallAsync(filePath, cancellationToken).ConfigureAwait(false);
            if (result.IsFailure)
            {
                UpdateLog.InstallFailed(_logger, result.Error);
            }

            return result;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return Fail("Установка обновления отменена.");
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            return Fail("Не удалось запустить установку обновления: " + ex.Message);
        }
    }

    private Result Fail(string error)
    {
        UpdateLog.InstallFailed(_logger, error);
        return Result.Fail(error);
    }
}
