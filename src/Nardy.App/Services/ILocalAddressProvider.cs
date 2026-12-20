using Nardy.App.Services.Network;

namespace Nardy.App.Services;

/// <summary>Локальный IPv4-адрес устройства для подсказки ведущему в Wi-Fi-игре.</summary>
public interface ILocalAddressProvider
{
    /// <summary>Возвращает адрес, по которому гостю доступен ведущий.</summary>
    /// <returns>IPv4-адрес или запасной адрес.</returns>
    string GetLocalAddress();
}

/// <summary>Адрес по умолчанию: выбор Wi-Fi/Ethernet-интерфейса с шлюзом через <see cref="LanNetwork"/>.</summary>
public sealed class DefaultLocalAddressProvider : ILocalAddressProvider
{
    /// <inheritdoc />
    public string GetLocalAddress() => LanNetwork.GetLocalAddressText();
}
