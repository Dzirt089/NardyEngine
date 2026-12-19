using Microsoft.Extensions.Logging;

namespace Nardy.App.Services;

/// <summary>Сообщения журнала хранилища положения окна (только `[LoggerMessage]`, AGENTS.md §7).</summary>
internal static partial class WindowPlacementStoreLog
{
    [LoggerMessage(EventId = 40, Level = LogLevel.Warning, Message = "Не удалось прочитать положение окна из {Path}: {Reason}")]
    public static partial void ReadFailed(ILogger logger, string path, string reason, Exception exception);

    [LoggerMessage(EventId = 41, Level = LogLevel.Warning, Message = "Не удалось сохранить положение окна в {Path}: {Reason}")]
    public static partial void WriteFailed(ILogger logger, string path, string reason, Exception exception);
}
