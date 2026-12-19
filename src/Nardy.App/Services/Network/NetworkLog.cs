using Microsoft.Extensions.Logging;

namespace Nardy.App.Services.Network;

/// <summary>Сообщения журнала локальной сети (только App).</summary>
internal static partial class NetworkLog
{
    /// <summary>Ошибка сети.</summary>
    [LoggerMessage(EventId = 70, Level = LogLevel.Warning, Message = "Сетевая операция не удалась: {Error}")]
    public static partial void NetworkFailed(ILogger logger, string error);

    /// <summary>Соединение с соперником закрыто.</summary>
    [LoggerMessage(EventId = 71, Level = LogLevel.Information, Message = "Сетевое соединение закрыто: {Reason}")]
    public static partial void ConnectionClosed(ILogger logger, string reason);

    /// <summary>Ошибка операции сокета при остановке.</summary>
    [LoggerMessage(EventId = 72, Level = LogLevel.Debug, Message = "Сокет остановлен: {Error}")]
    public static partial void SocketStopped(ILogger logger, string error);
}
