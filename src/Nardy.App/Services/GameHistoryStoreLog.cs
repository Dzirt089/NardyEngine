using Microsoft.Extensions.Logging;

namespace Nardy.App.Services;

/// <summary>Сообщения журнала истории партий (только `[LoggerMessage]`, AGENTS.md §7).</summary>
internal static partial class GameHistoryStoreLog
{
    [LoggerMessage(EventId = 30, Level = LogLevel.Warning, Message = "Не удалось прочитать историю партий из {Path}: {Reason}")]
    public static partial void ReadFailed(ILogger logger, string path, string reason, Exception exception);

    [LoggerMessage(EventId = 31, Level = LogLevel.Warning, Message = "Не удалось сохранить историю партий в {Path}: {Reason}")]
    public static partial void WriteFailed(ILogger logger, string path, string reason, Exception exception);
}
