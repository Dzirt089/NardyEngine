namespace Nardy.App.Services.Network;

/// <summary>Константы локальной сети (этап 26).</summary>
public static class NetworkOptions
{
    /// <summary>Версия протокола TCP-сообщений и UDP-объявлений.</summary>
    public const int ProtocolVersion = 1;

    /// <summary>Порт UDP-обнаружения комнат.</summary>
    public const int DiscoveryPort = 47825;

    /// <summary>Предпочтительный TCP-порт ведущего; при занятости берётся свободный.</summary>
    public const int DefaultTcpPort = 47820;

    /// <summary>Максимальный размер одного JSON-кадра.</summary>
    public const int MaxFrameBytes = 65536;

    /// <summary>Интервал широковещательных объявлений комнаты.</summary>
    public const int AnnouncementIntervalMs = 1500;

    /// <summary>Сколько живёт комната без нового объявления.</summary>
    public const int RoomLifetimeMs = 6000;

    /// <summary>Интервал heartbeat-пинга.</summary>
    public const int HeartbeatIntervalMs = 3000;

    /// <summary>Таймаут отсутствия пакетов от соперника.</summary>
    public const int HeartbeatTimeoutMs = 10000;

    /// <summary>Таймаут подключения к комнате.</summary>
    public const int ConnectTimeoutMs = 5000;

    /// <summary>Сколько гость ждёт ручного подтверждения ведущего.</summary>
    public const int JoinAcceptTimeoutMs = 120000;

    /// <summary>Максимум шагов в одном запросе хода.</summary>
    public const int MaxMovesPerRequest = 8;

    /// <summary>Магическая строка UDP-объявления комнаты.</summary>
    public const string RoomMagic = "nardy-room";

    /// <summary>Генерирует четырёхзначный код комнаты.</summary>
    /// <param name="random">Источник случайности.</param>
    /// <returns>Код из цифр 1000..9999.</returns>
    public static string GenerateRoomCode(Random random)
    {
        ArgumentNullException.ThrowIfNull(random);
        return random.Next(1000, 10000).ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
