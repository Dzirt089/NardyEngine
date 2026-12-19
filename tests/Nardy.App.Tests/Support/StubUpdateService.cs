using Nardy.App.Services.Updates;

namespace Nardy.App.Tests.Support;

/// <summary>Управляемая заглушка сервиса обновлений для тестов модели представления.</summary>
internal sealed class StubUpdateService : IUpdateService
{
    public string PlatformKey { get; set; } = "win-x64";

    public Func<CancellationToken, Task<Result<UpdateCheck>>>? OnCheck { get; set; }

    public Func<UpdateAsset, IProgress<UpdateDownloadProgress>?, CancellationToken, Task<Result<string>>>? OnDownload { get; set; }

    public Func<string, CancellationToken, Task<Result>>? OnInstall { get; set; }

    public int CheckCalls { get; private set; }

    public int DownloadCalls { get; private set; }

    public int InstallCalls { get; private set; }

    public Task<Result<UpdateCheck>> CheckAsync(CancellationToken cancellationToken = default)
    {
        CheckCalls++;
        return OnCheck?.Invoke(cancellationToken)
            ?? Task.FromResult(Result<UpdateCheck>.Fail("Нет данных для проверки."));
    }

    public Task<Result<string>> DownloadAsync(UpdateAsset asset, IProgress<UpdateDownloadProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        DownloadCalls++;
        return OnDownload?.Invoke(asset, progress, cancellationToken)
            ?? Task.FromResult(Result<string>.Fail("Нет данных для загрузки."));
    }

    public Task<Result> InstallAsync(string filePath, CancellationToken cancellationToken = default)
    {
        InstallCalls++;
        return OnInstall?.Invoke(filePath, cancellationToken) ?? Task.FromResult(Result.Ok());
    }
}
