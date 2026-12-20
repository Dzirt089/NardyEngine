using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;

namespace Nardy.App.Services.Network;

/// <summary>UDP-объявление комнаты в локальной сети.</summary>
public sealed class RoomAnnouncement
{
    /// <summary>Магическая строка протокола.</summary>
    public string Magic { get; set; } = NetworkOptions.RoomMagic;

    /// <summary>Версия протокола.</summary>
    public int Protocol { get; set; } = NetworkOptions.ProtocolVersion;

    /// <summary>Вариант нард (short/long).</summary>
    public string Variant { get; set; } = NardyVariant.Short.Name;

    /// <summary>Код комнаты.</summary>
    public string RoomCode { get; set; } = string.Empty;

    /// <summary>Имя ведущего.</summary>
    public string HostName { get; set; } = string.Empty;

    /// <summary>Адрес ведущего в локальной сети (необязателен для старых версий).</summary>
    public string? HostAddress { get; set; }

    /// <summary>TCP-порт ведущего.</summary>
    public int TcpPort { get; set; }
}

/// <summary>Найденная комната в локальной сети.</summary>
/// <param name="RoomCode">Код комнаты.</param>
/// <param name="Variant">Имя варианта.</param>
/// <param name="HostName">Имя ведущего.</param>
/// <param name="Address">IPv4-адрес ведущего.</param>
/// <param name="TcpPort">TCP-порт.</param>
/// <param name="LastSeen">Когда комната последний раз объявлялась.</param>
public sealed record RoomInfo(string RoomCode, string Variant, string HostName, string Address, int TcpPort, DateTimeOffset LastSeen)
{
    /// <summary>Строка комнаты для списка: имя ведущего, вариант и код.</summary>
    public string Title => $"{HostName} · {VariantTitle} · код {RoomCode}";

    /// <summary>Адрес и порт комнаты для списка.</summary>
    public string AddressText => $"{Address}:{TcpPort}";

    private string VariantTitle => Variant == NardyVariant.Long.Name ? "Длинные нарды" : "Короткие нарды";
}

/// <summary>Кодирование и разбор UDP-объявлений комнат.</summary>
public static class RoomDiscoveryProtocol
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>Кодирует объявление в UTF-8 JSON.</summary>
    /// <param name="announcement">Объявление.</param>
    /// <returns>Байты датаграммы.</returns>
    public static byte[] Encode(RoomAnnouncement announcement)
    {
        ArgumentNullException.ThrowIfNull(announcement);
        return JsonSerializer.SerializeToUtf8Bytes(announcement, Options);
    }

    /// <summary>Разбирает и проверяет объявление комнаты.</summary>
    /// <param name="data">Байты датаграммы.</param>
    /// <returns>Объявление или отказ.</returns>
    public static Result<RoomAnnouncement> Decode(ReadOnlySpan<byte> data)
    {
        if (data.Length == 0 || data.Length > 2048)
        {
            return Result<RoomAnnouncement>.Fail("Некорректный размер объявления комнаты.");
        }

        RoomAnnouncement? announcement;
        try
        {
            announcement = JsonSerializer.Deserialize<RoomAnnouncement>(data, Options);
        }
        catch (JsonException)
        {
            return Result<RoomAnnouncement>.Fail("Объявление комнаты повреждено.");
        }

        if (announcement is null || !string.Equals(announcement.Magic, NetworkOptions.RoomMagic, StringComparison.Ordinal))
        {
            return Result<RoomAnnouncement>.Fail("Чужой формат объявления комнаты.");
        }

        if (announcement.Protocol != NetworkOptions.ProtocolVersion)
        {
            return Result<RoomAnnouncement>.Fail("Неподдерживаемая версия протокола комнаты.");
        }

        if (string.IsNullOrWhiteSpace(announcement.RoomCode) || announcement.TcpPort is < 1 or > 65535)
        {
            return Result<RoomAnnouncement>.Fail("Некорректные данные комнаты.");
        }

        return Result<RoomAnnouncement>.Ok(announcement);
    }
}

/// <summary>Сетевые адреса и широковещательные точки для локальной сети.</summary>
public static class LanNetwork
{
    /// <summary>Возвращает IPv4-адреса для широковещательной отправки (включая 255.255.255.255).</summary>
    /// <param name="logger">Журнал для диагностики недоступных интерфейсов.</param>
    /// <returns>Уникальные адреса.</returns>
    public static IReadOnlyList<IPAddress> GetBroadcastAddresses(ILogger? logger = null)
    {
        var result = new HashSet<IPAddress> { IPAddress.Broadcast };
        try
        {
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.OperationalStatus != OperationalStatus.Up || nic.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                {
                    continue;
                }

                foreach (var unicast in nic.GetIPProperties().UnicastAddresses)
                {
                    if (unicast.Address.AddressFamily != AddressFamily.InterNetwork || unicast.IPv4Mask is null)
                    {
                        continue;
                    }

                    var address = unicast.Address.GetAddressBytes();
                    var mask = unicast.IPv4Mask.GetAddressBytes();
                    if (address.Length != 4 || mask.Length != 4)
                    {
                        continue;
                    }

                    var broadcast = new byte[4];
                    for (var index = 0; index < 4; index++)
                    {
                        broadcast[index] = (byte)(address[index] | (~mask[index] & 0xFF));
                    }

                    result.Add(new IPAddress(broadcast));
                }
            }
        }
        catch (Exception ex) when (ex is NetworkInformationException or PlatformNotSupportedException)
        {
            if (logger is not null)
            {
                NetworkLog.NetworkFailed(logger, ex.Message);
            }
        }

        return result.ToList().AsReadOnly();
    }

    /// <summary>
    /// Возвращает локальный IPv4-адрес для показа пользователю: предпочтительно Wi-Fi или Ethernet
    /// с шлюзом, а не VPN/туннель/виртуальный адаптер (иначе адрес из подсказки ведущего недоступен гостю).
    /// </summary>
    /// <returns>Адрес или <c>127.0.0.1</c>.</returns>
    public static string GetLocalAddressText()
    {
        try
        {
            string? best = null;
            var bestScore = int.MinValue;
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.OperationalStatus != OperationalStatus.Up || nic.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                {
                    continue;
                }

                var name = nic.Name.ToLowerInvariant();
                if (name.Contains("tun") || name.Contains("rmnet") || name.Contains("vpn")
                    || name.Contains("vethernet") || name.Contains("docker"))
                {
                    continue;
                }

                var properties = nic.GetIPProperties();
                var hasGateway = properties.GatewayAddresses.Any(gateway =>
                    gateway.Address.AddressFamily == AddressFamily.InterNetwork
                    && !gateway.Address.Equals(IPAddress.Any)
                    && !IPAddress.IsLoopback(gateway.Address));
                var score = nic.NetworkInterfaceType switch
                {
                    NetworkInterfaceType.Wireless80211 => 40,
                    NetworkInterfaceType.Ethernet or NetworkInterfaceType.GigabitEthernet or NetworkInterfaceType.FastEthernetT => 30,
                    _ => 0,
                };
                if (hasGateway)
                {
                    score += 50;
                }

                if (name.StartsWith("wl", StringComparison.Ordinal) || name.StartsWith("wlan", StringComparison.Ordinal))
                {
                    score += 20;
                }

                foreach (var unicast in properties.UnicastAddresses)
                {
                    if (unicast.Address.AddressFamily != AddressFamily.InterNetwork
                        || IPAddress.IsLoopback(unicast.Address)
                        || unicast.Address.ToString().StartsWith("169.254.", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = unicast.Address.ToString();
                    }
                }
            }

            if (best is not null)
            {
                return best;
            }
        }
        catch (Exception ex) when (ex is NetworkInformationException or PlatformNotSupportedException)
        {
            // На Android перечисление интерфейсов может быть недоступно — покажем запасной адрес.
            _ = ex;
        }

        return IPAddress.Loopback.ToString();
    }
}
