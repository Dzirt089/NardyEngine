using System.Globalization;
using Microsoft.Extensions.Logging;

namespace Nardy.App.Services;

/// <summary>
/// Локальный журнал сбоев (спека 22, §2): файл crash-ГГГГММДД.log в первом доступном каталоге из списка.
/// Ошибки записи не бросают исключений — журнал сбоев не должен ронять обработчик; старые файлы сверх MaxFiles удаляются.
/// </summary>
public sealed class CrashLog
{
    /// <summary>Сколько файлов сбоев хранится; более старые удаляются.</summary>
    public const int MaxFiles = 14;

    /// <summary>Начало имени файла сбоев.</summary>
    public const string FilePrefix = "crash-";

    private readonly IReadOnlyList<string> _directories;
    private readonly TimeProvider _time;
    private readonly ILogger<CrashLog>? _logger;

    /// <summary>Создаёт журнал сбоев.</summary>
    /// <param name="directories">Каталоги по приоритету: первый доступный для записи.</param>
    /// <param name="time">Часы: имя файла и отметка времени.</param>
    /// <param name="logger">Журнал приложения (необязателен) для ошибок записи.</param>
    public CrashLog(IReadOnlyList<string> directories, TimeProvider time, ILogger<CrashLog>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(directories);
        ArgumentNullException.ThrowIfNull(time);
        if (directories.Count == 0)
        {
            throw new ArgumentException("Нужен хотя бы один каталог для журнала сбоев.", nameof(directories));
        }

        _directories = directories;
        _time = time;
        _logger = logger;
    }

    /// <summary>Дописывает сбой из исключения.</summary>
    /// <param name="category">Откуда сбой (источник или категория журнала).</param>
    /// <param name="exception">Исключение.</param>
    /// <returns><see langword="true"/>, если запись удалась.</returns>
    public bool Write(string category, Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return Write(category, exception.Message, exception.ToString());
    }

    /// <summary>Дописывает сбой с сообщением.</summary>
    /// <param name="category">Откуда сбой.</param>
    /// <param name="message">Сообщение.</param>
    /// <param name="details">Подробности (например, трассировка); может быть пустым.</param>
    /// <returns><see langword="true"/>, если запись удалась.</returns>
    public bool Write(string category, string message, string? details = null)
    {
        var now = _time.GetLocalNow();
        var text = string.Create(CultureInfo.InvariantCulture, $"[{now:yyyy-MM-dd HH:mm:ss.fff}] {category}: {message}{Environment.NewLine}");
        if (!string.IsNullOrEmpty(details))
        {
            text += details + Environment.NewLine;
        }

        text += Environment.NewLine;
        return Append(text);
    }

    private bool Append(string text)
    {
        foreach (var directory in _directories)
        {
            try
            {
                Directory.CreateDirectory(directory);
                var file = Path.Combine(
                    directory,
                    string.Create(CultureInfo.InvariantCulture, $"{FilePrefix}{_time.GetLocalNow():yyyyMMdd}.log"));
                File.AppendAllText(file, text);
                Trim(directory);
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException or System.Security.SecurityException)
            {
                if (_logger is not null)
                {
                    CrashLogLog.WriteFailed(_logger, directory, ex.Message, ex);
                }
            }
        }

        return false;
    }

    private void Trim(string directory)
    {
        try
        {
            var files = new DirectoryInfo(directory).GetFiles(FilePrefix + "*.log");
            if (files.Length <= MaxFiles)
            {
                return;
            }

            Array.Sort(files, (left, right) => string.CompareOrdinal(left.Name, right.Name));
            for (var index = 0; index < files.Length - MaxFiles; index++)
            {
                files[index].Delete();
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or System.Security.SecurityException)
        {
            if (_logger is not null)
            {
                CrashLogLog.WriteFailed(_logger, directory, ex.Message, ex);
            }
        }
    }
}
