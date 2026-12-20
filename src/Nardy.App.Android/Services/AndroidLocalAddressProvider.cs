using Android.Content;
using Android.Net;
using Android.Net.Wifi;
using Nardy.App.Services;

namespace Nardy.App.Android.Services;

/// <summary>Локальный IPv4-адрес Android: активная сеть через ConnectivityManager (обычно Wi-Fi 192.168.x.x).</summary>
public sealed class AndroidLocalAddressProvider : ILocalAddressProvider
{
    private readonly Context _context;

    /// <summary>Создаёт провайдер адреса.</summary>
    /// <param name="context">Контекст приложения.</param>
    public AndroidLocalAddressProvider(Context context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    /// <inheritdoc />
    public string GetLocalAddress()
    {
        try
        {
            // На Android 11+ WifiInfo.IpAddress устарел, но остаётся доступным на minSdk 24 и не зависит от активного VPN.
#pragma warning disable CA1422
            var wifi = (_context.GetSystemService(Context.WifiService) as WifiManager)?.ConnectionInfo?.IpAddress ?? 0;
#pragma warning restore CA1422
            if (wifi != 0)
            {
                var fromWifi = new System.Net.IPAddress(new[]
                {
                    (byte)(wifi & 0xFF),
                    (byte)((wifi >> 8) & 0xFF),
                    (byte)((wifi >> 16) & 0xFF),
                    (byte)((wifi >> 24) & 0xFF),
                });
                if (!System.Net.IPAddress.IsLoopback(fromWifi))
                {
                    return fromWifi.ToString();
                }
            }
        }
        catch (Java.Lang.Exception)
        {
            // Ниже попробуем перечислить сети через ConnectivityManager.
        }

        try
        {
            var manager = _context.GetSystemService(Context.ConnectivityService) as ConnectivityManager;
            if (manager is not null)
            {
                // GetAllNetworks нужен, чтобы найти Wi-Fi среди сетей при активном VPN; на API 31+ метод устарел,
                // но продолжает работать и остаётся единственным способом увидеть все интерфейсы на minSdk 24.
#pragma warning disable CA1422
                var networks = manager.GetAllNetworks();
#pragma warning restore CA1422
                if (networks is not null)
                {
                    foreach (var network in networks)
                    {
                        var properties = manager.GetLinkProperties(network);
                        var name = properties?.InterfaceName ?? string.Empty;
                        if (!name.StartsWith("wlan", StringComparison.OrdinalIgnoreCase)
                            && !name.StartsWith("eth", StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        var address = FindIpv4(properties);
                        if (address is not null)
                        {
                            return address;
                        }
                    }
                }
            }
        }
        catch (Java.Lang.Exception)
        {
            // Сеть могла смениться во время чтения — ниже подставим общий способ.
        }

        return new DefaultLocalAddressProvider().GetLocalAddress();
    }

    private static string? FindIpv4(LinkProperties? properties)
    {
        if (properties is null)
        {
            return null;
        }

        foreach (var link in properties.LinkAddresses)
        {
            if (link.Address is Java.Net.Inet4Address address && !address.IsLoopbackAddress)
            {
                var text = address.HostAddress;
                if (!string.IsNullOrWhiteSpace(text))
                {
                    return text;
                }
            }
        }

        return null;
    }
}
