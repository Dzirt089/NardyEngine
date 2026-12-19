using System.Net.Http;
using Microsoft.Extensions.Logging;

namespace Nardy.App.Services.Updates;

/// <summary>Проверяет наличие новой версии по статическому манифесту обновлений.</summary>
public sealed class UpdateChecker
{
    private readonly HttpClient _http;
    private readonly string _manifestUrl;
    private readonly AppSemanticVersion _current;
    private readonly ILogger<UpdateChecker> _logger;

    /// <summary>Создаёт проверяющий.</summary>
    /// <param name="http">HTTP-клиент.</param>
    /// <param name="manifestUrl">Абсолютный адрес манифеста.</param>
    /// <param name="currentVersion">Текущая версия приложения.</param>
    /// <param name="logger">Журнал.</param>
    public UpdateChecker(HttpClient http, string manifestUrl, string currentVersion, ILogger<UpdateChecker> logger)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(logger);
        if (!Uri.TryCreate(manifestUrl, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            throw new ArgumentException("Некорректный адрес манифеста обновлений.", nameof(manifestUrl));
        }

        var current = AppSemanticVersion.Parse(currentVersion);
        if (current.IsFailure)
        {
            throw new ArgumentException(current.Error, nameof(currentVersion));
        }

        _http = http;
        _manifestUrl = uri.AbsoluteUri;
        _current = current.Value;
        _logger = logger;
    }

    /// <summary>Текущая версия, с которой сравнивается манифест.</summary>
    public AppSemanticVersion CurrentVersion => _current;

    /// <summary>Запрашивает манифест и сравнивает версии.</summary>
    /// <param name="cancellationToken">Отмена запроса.</param>
    /// <returns>Итог проверки или отказ.</returns>
    public async Task<Result<UpdateCheck>> CheckAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _http.GetAsync(_manifestUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return Fail($"Сервер обновлений ответил кодом {(int)response.StatusCode}.");
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            var manifest = UpdateManifestParser.Parse(json);
            if (manifest.IsFailure)
            {
                return Fail(manifest.Error);
            }

            return Result<UpdateCheck>.Ok(new UpdateCheck(manifest.Value, _current, manifest.Value.Version > _current));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return Fail("Проверка обновлений отменена.");
        }
        catch (TaskCanceledException)
        {
            return Fail("Сервер обновлений не ответил вовремя.");
        }
        catch (HttpRequestException ex)
        {
            return Fail("Не удалось связаться с сервером обновлений: " + ex.Message);
        }
        catch (IOException ex)
        {
            return Fail("Не удалось прочитать ответ сервера обновлений: " + ex.Message);
        }
    }

    private Result<UpdateCheck> Fail(string error)
    {
        UpdateLog.CheckFailed(_logger, error);
        return Result<UpdateCheck>.Fail(error);
    }
}
