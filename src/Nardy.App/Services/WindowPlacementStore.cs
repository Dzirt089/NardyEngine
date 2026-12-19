using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Nardy.App.Services;

/// <summary>
/// Положение окна Desktop в JSON-файле (`window.json` рядом с настройками, спека 21, §4). Путь выдаёт голова.
/// Ошибки файловой системы и разбора превращаются в <see cref="Result"/> и пишутся в журнал: окно из-за них не падает.
/// </summary>
public sealed class WindowPlacementStore : IWindowPlacementStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
    };

    private readonly string _filePath;
    private readonly ILogger<WindowPlacementStore> _logger;

    /// <summary>Создаёт хранилище.</summary>
    /// <param name="filePath">Полный путь к файлу положения окна.</param>
    /// <param name="logger">Журнал.</param>
    public WindowPlacementStore(string filePath, ILogger<WindowPlacementStore> logger)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentNullException.ThrowIfNull(logger);
        _filePath = filePath;
        _logger = logger;
    }

    /// <inheritdoc />
    public Result<WindowPlacement> Load()
    {
        if (!File.Exists(_filePath))
        {
            return Result<WindowPlacement>.Fail("Файл положения окна ещё не создан.");
        }

        try
        {
            var json = File.ReadAllText(_filePath);
            var placement = JsonSerializer.Deserialize<WindowPlacement>(json, JsonOptions);
            return placement is null
                ? Result<WindowPlacement>.Fail("Файл положения окна пуст.")
                : Result<WindowPlacement>.Ok(placement);
        }
        catch (JsonException ex)
        {
            WindowPlacementStoreLog.ReadFailed(_logger, _filePath, ex.Message, ex);
            return Result<WindowPlacement>.Fail("Файл положения окна повреждён.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or System.Security.SecurityException)
        {
            WindowPlacementStoreLog.ReadFailed(_logger, _filePath, ex.Message, ex);
            return Result<WindowPlacement>.Fail("Нет доступа к файлу положения окна.");
        }
    }

    /// <inheritdoc />
    public Result Save(WindowPlacement placement)
    {
        ArgumentNullException.ThrowIfNull(placement);
        try
        {
            var directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            // На Unix rename поверх открытого файла не замечает блокировку (flock — советующий): пробное открытие
            // даёт одинаковый отказ «файл занят» на Windows и Unix, как и обещает контракт хранилища.
            if (File.Exists(_filePath))
            {
                using var probe = new FileStream(_filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            }

            // Сначала временный файл: оборванная запись не портит прежнее положение окна.
            var temporary = _filePath + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(placement, JsonOptions));
            File.Move(temporary, _filePath, overwrite: true);
            return Result.Ok();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException or System.Security.SecurityException)
        {
            WindowPlacementStoreLog.WriteFailed(_logger, _filePath, ex.Message, ex);
            return Result.Fail("Не удалось сохранить положение окна: нет доступа к файлу.");
        }
    }
}
