using System.Text.Json;
using System.Text.RegularExpressions;

namespace Nardy.App.Services.Updates;

/// <summary>Разбор и проверка <c>update.json</c>.</summary>
public static partial class UpdateManifestParser
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    /// <summary>Разбирает JSON манифеста и проверяет обязательные поля и безопасность имён/ссылок.</summary>
    /// <param name="json">Текст JSON.</param>
    /// <returns>Манифест или отказ.</returns>
    public static Result<UpdateManifest> Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Result<UpdateManifest>.Fail("Манифест обновлений пуст.");
        }

        ManifestDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<ManifestDto>(json, Options);
        }
        catch (JsonException)
        {
            return Result<UpdateManifest>.Fail("Манифест обновлений повреждён.");
        }

        if (dto is null)
        {
            return Result<UpdateManifest>.Fail("Манифест обновлений пуст.");
        }

        var version = AppSemanticVersion.Parse(dto.Version);
        if (version.IsFailure)
        {
            return Result<UpdateManifest>.Fail("В манифесте обновлений некорректная версия: " + version.Error);
        }

        if (dto.Assets is null || dto.Assets.Count == 0)
        {
            return Result<UpdateManifest>.Fail("В манифесте обновлений нет файлов.");
        }

        var assets = new Dictionary<string, UpdateAsset>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in dto.Assets)
        {
            if (string.IsNullOrWhiteSpace(pair.Key) || pair.Value is null)
            {
                return Result<UpdateManifest>.Fail("В манифесте обновлений пустой ключ платформы.");
            }

            var asset = pair.Value;
            var name = asset.Name?.Trim() ?? string.Empty;
            if (name.Length == 0 || name != Path.GetFileName(name) || name is "." or "..")
            {
                return Result<UpdateManifest>.Fail($"Некорректное имя файла обновления для {pair.Key}.");
            }

            if (!Uri.TryCreate(asset.Url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
            {
                return Result<UpdateManifest>.Fail($"Некорректная ссылка обновления для {pair.Key}.");
            }

            var hash = asset.Sha256?.Trim() ?? string.Empty;
            if (!Sha256Regex().IsMatch(hash))
            {
                return Result<UpdateManifest>.Fail($"Некорректная контрольная сумма обновления для {pair.Key}.");
            }

            if (asset.Size < 0)
            {
                return Result<UpdateManifest>.Fail($"Некорректный размер обновления для {pair.Key}.");
            }

            assets[pair.Key] = new UpdateAsset(name, uri.AbsoluteUri, hash, asset.Size);
        }

        return Result<UpdateManifest>.Ok(new UpdateManifest(
            version.Value,
            dto.Tag?.Trim() ?? string.Empty,
            dto.PublishedAt?.Trim() ?? string.Empty,
            dto.Commit?.Trim() ?? string.Empty,
            assets));
    }

    [GeneratedRegex("^[0-9a-fA-F]{64}$", RegexOptions.CultureInvariant)]
    private static partial Regex Sha256Regex();

    private sealed class ManifestDto
    {
        public string? Version { get; set; }

        public string? Tag { get; set; }

        public string? PublishedAt { get; set; }

        public string? Commit { get; set; }

        public Dictionary<string, AssetDto?>? Assets { get; set; }
    }

    private sealed class AssetDto
    {
        public string? Name { get; set; }

        public string? Url { get; set; }

        public string? Sha256 { get; set; }

        public long Size { get; set; }
    }
}

/// <summary>Итог проверки обновлений.</summary>
/// <param name="Manifest">Манифест сервера.</param>
/// <param name="Current">Текущая версия приложения.</param>
/// <param name="IsNewer">Версия манифеста строго новее текущей.</param>
public sealed record UpdateCheck(UpdateManifest Manifest, AppSemanticVersion Current, bool IsNewer);

/// <summary>Прогресс загрузки обновления.</summary>
/// <param name="BytesReceived">Скачано байт.</param>
/// <param name="TotalBytes">Полный размер; 0 — неизвестен.</param>
public sealed record UpdateDownloadProgress(long BytesReceived, long TotalBytes)
{
    /// <summary>Процент загрузки 0..100 или 0, если размер неизвестен.</summary>
    public int Percent => TotalBytes > 0 ? (int)Math.Clamp(BytesReceived * 100L / TotalBytes, 0L, 100L) : 0;
}
