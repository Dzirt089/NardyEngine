using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Nardy.App.Services;

/// <summary>
/// Настройки в JSON-файле (D-011). Путь выдаёт голова (каталог данных платформы). Ошибки файловой системы и разбора
/// превращаются в <see cref="Result"/> и пишутся в журнал: приложение из-за настроек не падает.
/// </summary>
public sealed class SettingsStore : ISettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
    };

    private readonly string _filePath;
    private readonly ILogger<SettingsStore> _logger;

    /// <summary>Создаёт хранилище.</summary>
    /// <param name="filePath">Полный путь к файлу настроек.</param>
    /// <param name="logger">Журнал.</param>
    public SettingsStore(string filePath, ILogger<SettingsStore> logger)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentNullException.ThrowIfNull(logger);
        _filePath = filePath;
        _logger = logger;
    }

    /// <inheritdoc />
    public Result<AppSettings> Load()
    {
        if (!File.Exists(_filePath))
        {
            return Result<AppSettings>.Fail("Файл настроек ещё не создан.");
        }

        try
        {
            var json = File.ReadAllText(_filePath);
            var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
            return settings is null
                ? Result<AppSettings>.Fail("Файл настроек пуст.")
                : Result<AppSettings>.Ok(settings);
        }
        catch (JsonException ex)
        {
            SettingsStoreLog.ReadFailed(_logger, _filePath, ex.Message, ex);
            return Result<AppSettings>.Fail("Файл настроек повреждён.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or System.Security.SecurityException)
        {
            SettingsStoreLog.ReadFailed(_logger, _filePath, ex.Message, ex);
            return Result<AppSettings>.Fail("Нет доступа к файлу настроек.");
        }
    }

    /// <inheritdoc />
    public Result Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        try
        {
            var directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            // Сначала временный файл: оборванная запись не портит прежние настройки.
            var temporary = _filePath + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(settings, JsonOptions));
            File.Move(temporary, _filePath, overwrite: true);
            return Result.Ok();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException or System.Security.SecurityException)
        {
            SettingsStoreLog.WriteFailed(_logger, _filePath, ex.Message, ex);
            return Result.Fail("Не удалось сохранить настройки: нет доступа к файлу.");
        }
    }
}
