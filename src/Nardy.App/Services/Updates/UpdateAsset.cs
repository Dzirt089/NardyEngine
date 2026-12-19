namespace Nardy.App.Services.Updates;

/// <summary>Файл обновления для одной платформы из манифеста.</summary>
/// <param name="Name">Имя файла без пути.</param>
/// <param name="Url">Полный HTTP(S)-адрес файла.</param>
/// <param name="Sha256">Ожидаемая SHA-256 в hex.</param>
/// <param name="Size">Ожидаемый размер в байтах; 0 — не проверяется.</param>
public sealed record UpdateAsset(string Name, string Url, string Sha256, long Size = 0);

/// <summary>Проверенный манифест обновлений.</summary>
/// <param name="Version">Версия манифеста.</param>
/// <param name="Tag">Тег релиза.</param>
/// <param name="PublishedAt">Дата публикации (ISO 8601), если указана.</param>
/// <param name="Commit">Коммит релиза, если указан.</param>
/// <param name="Assets">Файлы обновления по ключам платформ.</param>
public sealed record UpdateManifest(
    AppSemanticVersion Version,
    string Tag,
    string PublishedAt,
    string Commit,
    IReadOnlyDictionary<string, UpdateAsset> Assets)
{
    /// <summary>Адрес манифеста в плавающем релизе <c>latest</c>.</summary>
    public const string DefaultUrl = "https://github.com/Dzirt089/NardyEngine/releases/download/latest/update.json";
}
