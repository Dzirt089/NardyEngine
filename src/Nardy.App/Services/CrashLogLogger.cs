using Microsoft.Extensions.Logging;

namespace Nardy.App.Services;

/// <summary>Дублирует ошибки и критические сообщения журнала в файл сбоев (спека 22, §2).</summary>
public sealed class CrashLogLogger : ILoggerProvider
{
    private readonly CrashLog _crashLog;

    /// <summary>Создаёт провайдер.</summary>
    /// <param name="crashLog">Куда дублировать ошибки.</param>
    public CrashLogLogger(CrashLog crashLog)
    {
        ArgumentNullException.ThrowIfNull(crashLog);
        _crashLog = crashLog;
    }

    /// <inheritdoc />
    public ILogger CreateLogger(string categoryName) => new CrashLogger(_crashLog, categoryName);

    /// <inheritdoc />
    public void Dispose()
    {
    }

    private sealed class CrashLogger : ILogger
    {
        private readonly CrashLog _crashLog;
        private readonly string _category;

        public CrashLogger(CrashLog crashLog, string category)
        {
            _crashLog = crashLog;
            _category = category;
        }

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Error;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            if (exception is not null)
            {
                _crashLog.Write(_category, exception);
            }
            else
            {
                _crashLog.Write(_category, formatter(state, exception));
            }
        }
    }
}
