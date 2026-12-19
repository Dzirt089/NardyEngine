using System.Net.Http;
using System.Security.Cryptography;
using Microsoft.Extensions.Logging;

namespace Nardy.App.Services.Updates;

/// <summary>Скачивает файл обновления во временный <c>.part</c> и проверяет размер и SHA-256.</summary>
public sealed class UpdateDownloader
{
    private const int BufferSize = 81920;
    private readonly HttpClient _http;
    private readonly ILogger<UpdateDownloader> _logger;

    /// <summary>Создаёт загрузчик.</summary>
    /// <param name="http">HTTP-клиент.</param>
    /// <param name="logger">Журнал.</param>
    public UpdateDownloader(HttpClient http, ILogger<UpdateDownloader> logger)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(logger);
        _http = http;
        _logger = logger;
    }

    /// <summary>Скачивает и проверяет файл обновления.</summary>
    /// <param name="asset">Описание файла из манифеста.</param>
    /// <param name="directory">Каталог для скачивания.</param>
    /// <param name="progress">Получатель прогресса; может быть <see langword="null"/>.</param>
    /// <param name="cancellationToken">Отмена загрузки.</param>
    /// <returns>Путь к готовому файлу или отказ.</returns>
    public async Task<Result<string>> DownloadAsync(
        UpdateAsset asset,
        string directory,
        IProgress<UpdateDownloadProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(asset);
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        if (string.IsNullOrWhiteSpace(asset.Name) || asset.Name != Path.GetFileName(asset.Name) || asset.Name is "." or "..")
        {
            return Fail("Некорректное имя файла обновления.");
        }

        if (!Uri.TryCreate(asset.Url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            return Fail("Некорректная ссылка на обновление.");
        }

        Directory.CreateDirectory(directory);
        var target = Path.Combine(directory, asset.Name);
        var part = target + ".part";
        try
        {
            using var response = await _http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return Fail($"Не удалось скачать обновление: сервер ответил кодом {(int)response.StatusCode}.");
            }

            var total = response.Content.Headers.ContentLength ?? (asset.Size > 0 ? asset.Size : 0);
            if (asset.Size > 0 && total > 0 && asset.Size != total)
            {
                return Fail("Размер файла обновления не совпадает с манифестом.");
            }

            using var input = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            await using (var output = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None, BufferSize, useAsync: true))
            using (var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            {
                var buffer = new byte[BufferSize];
                long received = 0;
                int read;
                while ((read = await input.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
                {
                    await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
                    hash.AppendData(buffer, 0, read);
                    received += read;
                    progress?.Report(new UpdateDownloadProgress(received, total));
                }

                if (asset.Size > 0 && received != asset.Size)
                {
                    output.Close();
                    return FailAfterCleanup(part, "Размер скачанного обновления не совпадает с манифестом.");
                }

                var actual = Convert.ToHexString(hash.GetHashAndReset());
                if (!string.Equals(actual, asset.Sha256, StringComparison.OrdinalIgnoreCase))
                {
                    output.Close();
                    return FailAfterCleanup(part, "Контрольная сумма обновления не совпадает с манифестом.");
                }
            }

            File.Move(part, target, overwrite: true);
            progress?.Report(new UpdateDownloadProgress(new FileInfo(target).Length, asset.Size > 0 ? asset.Size : total));
            return Result<string>.Ok(target);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            TryDelete(part);
            return Fail("Загрузка обновления отменена.");
        }
        catch (TaskCanceledException)
        {
            TryDelete(part);
            return Fail("Загрузка обновления не завершилась вовремя.");
        }
        catch (HttpRequestException ex)
        {
            TryDelete(part);
            return Fail("Не удалось скачать обновление: " + ex.Message);
        }
        catch (IOException ex)
        {
            TryDelete(part);
            return Fail("Не удалось сохранить обновление: " + ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            TryDelete(part);
            return Fail("Нет доступа для сохранения обновления: " + ex.Message);
        }
    }

    private Result<string> FailAfterCleanup(string part, string error)
    {
        TryDelete(part);
        return Fail(error);
    }

    private Result<string> Fail(string error)
    {
        UpdateLog.DownloadFailed(_logger, error);
        return Result<string>.Fail(error);
    }

    private void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException ex)
        {
            UpdateLog.CleanupFailed(_logger, ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            UpdateLog.CleanupFailed(_logger, ex.Message);
        }
    }
}
