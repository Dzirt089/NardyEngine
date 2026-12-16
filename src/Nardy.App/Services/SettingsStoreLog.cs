using Microsoft.Extensions.Logging;

namespace Nardy.App.Services;

/// <summary>Сообщения журнала хранилища настроек (только `[LoggerMessage]`, AGENTS.md §7).</summary>
internal static partial class SettingsStoreLog
{
    [LoggerMessage(EventId = 20, Level = LogLevel.Warning, Message = "Не удалось прочитать настройки из {Path}: {Reason}")]
    public static partial void ReadFailed(ILogger logger, string path, string reason, Exception exception);

    [LoggerMessage(EventId = 21, Level = LogLevel.Warning, Message = "Не удалось сохранить настройки в {Path}: {Reason}")]
    public static partial void WriteFailed(ILogger logger, string path, string reason, Exception exception);
}
