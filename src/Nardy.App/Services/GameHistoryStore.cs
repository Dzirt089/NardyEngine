using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Nardy.App.Services;

/// <summary>История партий в JSON-файле рядом с настройками; запись через временный файл.</summary>
public sealed class GameHistoryStore : IGameHistoryStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
    };

    private readonly string _filePath;
    private readonly ILogger<GameHistoryStore> _logger;

    /// <summary>Создаёт хранилище.</summary>
    /// <param name="filePath">Путь к файлу истории.</param>
    /// <param name="logger">Журнал.</param>
    public GameHistoryStore(string filePath, ILogger<GameHistoryStore> logger)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentNullException.ThrowIfNull(logger);
        _filePath = filePath;
        _logger = logger;
    }

    /// <inheritdoc />
    public IReadOnlyList<GameRecord> Load()
    {
        if (!File.Exists(_filePath))
        {
            return Array.Empty<GameRecord>();
        }

        try
        {
            var records = JsonSerializer.Deserialize<List<GameRecord>>(File.ReadAllText(_filePath), JsonOptions);
            return records is null ? Array.Empty<GameRecord>() : records.AsReadOnly();
        }
        catch (JsonException ex)
        {
            GameHistoryStoreLog.ReadFailed(_logger, _filePath, ex.Message, ex);
            return Array.Empty<GameRecord>();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or System.Security.SecurityException)
        {
            GameHistoryStoreLog.ReadFailed(_logger, _filePath, ex.Message, ex);
            return Array.Empty<GameRecord>();
        }
    }

    /// <inheritdoc />
    public Result Append(GameRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        var records = GameHistory.Append(Load(), record);
        try
        {
            var directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var temporary = _filePath + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(records, JsonOptions));
            File.Move(temporary, _filePath, overwrite: true);
            return Result.Ok();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException or System.Security.SecurityException)
        {
            GameHistoryStoreLog.WriteFailed(_logger, _filePath, ex.Message, ex);
            return Result.Fail("Не удалось сохранить историю партий: нет доступа к файлу.");
        }
    }
}
