using Microsoft.Extensions.Logging;

namespace Nardy.App.Services;

/// <summary>Сообщения журнала самого журнала сбоев (только `[LoggerMessage]`, AGENTS.md §7).</summary>
internal static partial class CrashLogLog
{
    [LoggerMessage(EventId = 50, Level = LogLevel.Warning, Message = "Не удалось записать журнал сбоев в {Directory}: {Reason}")]
    public static partial void WriteFailed(ILogger logger, string directory, string reason, Exception exception);
}
