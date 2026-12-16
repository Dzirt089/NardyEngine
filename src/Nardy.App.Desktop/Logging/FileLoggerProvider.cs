using Microsoft.Extensions.Logging;

namespace Nardy.App.Desktop.Logging;

/// <summary>
/// Провайдер журнала в файл: по одному файлу на день (`nardy-ГГГГММДД.log`). Собственный и маленький, чтобы не добавлять пакет
/// (D-011, backend.md §9). Отказ записи не роняет приложение: провайдер отключается и запоминает причину в <see cref="LastError"/>.
/// </summary>
internal sealed class FileLoggerProvider : ILoggerProvider
{
    private readonly object _gate = new();
    private readonly string _directory;
    private readonly TimeProvider _time;
    private readonly LogLevel _minimumLevel;
    private bool _disabled;

    /// <summary>Создаёт провайдер.</summary>
    /// <param name="directory">Каталог журналов.</param>
    /// <param name="time">Источник времени.</param>
    /// <param name="minimumLevel">Наименьший уровень сообщений, попадающих в файл.</param>
    public FileLoggerProvider(string directory, TimeProvider time, LogLevel minimumLevel)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        ArgumentNullException.ThrowIfNull(time);
        _directory = directory;
        _time = time;
        _minimumLevel = minimumLevel;
    }

    /// <summary>Причина, по которой запись в файл отключена; <see langword="null"/>, пока всё в порядке.</summary>
    public string? LastError { get; private set; }

    /// <inheritdoc />
    public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);

    /// <inheritdoc />
    public void Dispose()
    {
        // Открытых дескрипторов нет: каждая запись открывает и закрывает файл.
    }

    private static string LevelTitle(LogLevel level) => level switch
    {
        LogLevel.Trace => "Трассировка",
        LogLevel.Debug => "Отладка",
        LogLevel.Information => "Инфо",
        LogLevel.Warning => "Предупреждение",
        LogLevel.Error => "Ошибка",
        LogLevel.Critical => "Критично",
        _ => "—",
    };

    private void Write(LogLevel level, string category, string message, Exception? exception)
    {
        if (level < _minimumLevel)
        {
            return;
        }

        var now = _time.GetLocalNow();
        var line = $"{now:yyyy-MM-dd HH:mm:ss.fff} [{LevelTitle(level)}] {category}: {message}{Environment.NewLine}";
        if (exception is not null)
        {
            line += exception + Environment.NewLine;
        }

        lock (_gate)
        {
            if (_disabled)
            {
                return;
            }

            try
            {
                Directory.CreateDirectory(_directory);
                File.AppendAllText(Path.Combine(_directory, $"nardy-{now:yyyyMMdd}.log"), line);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or System.Security.SecurityException)
            {
                // Журнал нельзя записать в сам журнал: причина остаётся в LastError, приложение продолжает работать.
                _disabled = true;
                LastError = ex.Message;
            }
        }
    }

    private sealed class FileLogger : ILogger
    {
        private readonly FileLoggerProvider _owner;
        private readonly string _category;

        public FileLogger(FileLoggerProvider owner, string category)
        {
            _owner = owner;
            _category = category;
        }

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None && logLevel >= _owner._minimumLevel;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            ArgumentNullException.ThrowIfNull(formatter);
            if (IsEnabled(logLevel))
            {
                _owner.Write(logLevel, _category, formatter(state, exception), exception);
            }
        }
    }
}
