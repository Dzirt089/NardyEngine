using Microsoft.Extensions.Logging;

namespace Nardy.App.Desktop.Logging;

/// <summary>Сообщения журнала запуска Desktop (только `[LoggerMessage]`, на русском; AGENTS.md §7).</summary>
internal static partial class DesktopLog
{
    [LoggerMessage(EventId = 100, Level = LogLevel.Information, Message = "Запуск Нарды. Каталог программы: {Directory}")]
    public static partial void Started(ILogger logger, string directory);

    [LoggerMessage(EventId = 101, Level = LogLevel.Critical, Message = "Приложение не удалось запустить.")]
    public static partial void StartupFailed(ILogger logger, Exception exception);

    [LoggerMessage(EventId = 102, Level = LogLevel.Information, Message = "Модель коротких нард не найдена: нейросетевые уровни скрыты.")]
    public static partial void ModelNotFound(ILogger logger);

    [LoggerMessage(EventId = 103, Level = LogLevel.Information, Message = "Модель коротких нард загружена: {Directory}")]
    public static partial void ModelLoaded(ILogger logger, string directory);

    [LoggerMessage(EventId = 104, Level = LogLevel.Warning, Message = "Модель коротких нард не загружена ({Reason}): нейросетевые уровни скрыты.")]
    public static partial void ModelLoadFailed(ILogger logger, string reason);

    [LoggerMessage(EventId = 105, Level = LogLevel.Error, Message = "Ошибка при загрузке библиотеки ONNX Runtime: нейросетевые уровни скрыты.")]
    public static partial void ModelRuntimeFailed(ILogger logger, Exception exception);
}
