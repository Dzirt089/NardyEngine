using Microsoft.Extensions.Logging;

namespace Nardy.App.Services.Updates;

/// <summary>Сообщения журнала обновлений (только App).</summary>
internal static partial class UpdateLog
{
    /// <summary>Ошибка проверки обновлений.</summary>
    [LoggerMessage(EventId = 60, Level = LogLevel.Warning, Message = "Проверка обновлений не удалась: {Error}")]
    public static partial void CheckFailed(ILogger logger, string error);

    /// <summary>Ошибка загрузки обновления.</summary>
    [LoggerMessage(EventId = 61, Level = LogLevel.Warning, Message = "Загрузка обновления не удалась: {Error}")]
    public static partial void DownloadFailed(ILogger logger, string error);

    /// <summary>Ошибка установки обновления.</summary>
    [LoggerMessage(EventId = 62, Level = LogLevel.Warning, Message = "Установка обновления не удалась: {Error}")]
    public static partial void InstallFailed(ILogger logger, string error);

    /// <summary>Не удалось удалить временный файл загрузки.</summary>
    [LoggerMessage(EventId = 63, Level = LogLevel.Debug, Message = "Не удалось удалить временный файл обновления: {Error}")]
    public static partial void CleanupFailed(ILogger logger, string error);

    /// <summary>Непредвиденная ошибка операции обновления в модели представления.</summary>
    [LoggerMessage(EventId = 64, Level = LogLevel.Warning, Message = "Операция обновления завершилась ошибкой: {Error}")]
    public static partial void UiFailed(ILogger logger, string error);
}
