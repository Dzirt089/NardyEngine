using Microsoft.Extensions.Logging;

namespace Nardy.App.ViewModels;

/// <summary>Сообщения журнала главной модели представления (только <c>[LoggerMessage]</c>, AGENTS.md §7).</summary>
internal static partial class MainViewModelLog
{
    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Новая партия: вариант {Variant}, уровень {Level}, человек играет: {Color}.")]
    public static partial void GameStarted(ILogger logger, string variant, string level, string color);

    [LoggerMessage(EventId = 2, Level = LogLevel.Warning, Message = "Ход отклонён правилами: {Reason}")]
    public static partial void MoveRejected(ILogger logger, string reason);

    [LoggerMessage(EventId = 3, Level = LogLevel.Information, Message = "ИИ сыграл шагов: {Steps}.")]
    public static partial void AiTurnApplied(ILogger logger, int steps);

    [LoggerMessage(EventId = 4, Level = LogLevel.Error, Message = "Ход ИИ завершился ошибкой.")]
    public static partial void AiTurnFailed(ILogger logger, Exception exception);

    [LoggerMessage(EventId = 5, Level = LogLevel.Warning, Message = "Ход ИИ отклонён правилами: {Reason}")]
    public static partial void AiMoveRejected(ILogger logger, string reason);

    [LoggerMessage(EventId = 6, Level = LogLevel.Error, Message = "Не удалось создать ИИ: {Reason}")]
    public static partial void AiCreationFailed(ILogger logger, string reason);

    [LoggerMessage(EventId = 7, Level = LogLevel.Information, Message = "Настройки по умолчанию: {Reason}")]
    public static partial void SettingsDefaulted(ILogger logger, string reason);

    [LoggerMessage(EventId = 8, Level = LogLevel.Warning, Message = "Не удалось сохранить настройки: {Reason}")]
    public static partial void SettingsSaveFailed(ILogger logger, string reason);

    [LoggerMessage(EventId = 9, Level = LogLevel.Warning, Message = "Настройка «{Setting}» содержит неизвестное значение «{Value}»: взято значение по умолчанию.")]
    public static partial void SettingIgnored(ILogger logger, string setting, string value);

    [LoggerMessage(EventId = 10, Level = LogLevel.Warning, Message = "Наставник не смог разобрать ход.")]
    public static partial void MentorFailed(ILogger logger, Exception exception);

    [LoggerMessage(EventId = 11, Level = LogLevel.Warning, Message = "Не удалось сохранить историю партий: {Reason}")]
    public static partial void HistorySaveFailed(ILogger logger, string reason);

    [LoggerMessage(EventId = 12, Level = LogLevel.Warning, Message = "Не удалось закрыть сетевое соединение: {Reason}")]
    public static partial void NetworkCleanupFailed(ILogger logger, string reason);
}
