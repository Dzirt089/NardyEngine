namespace Nardy.App.Services;

/// <summary>Имя игрока для объявлений локальной игры по Wi-Fi.</summary>
public interface IPlayerNameProvider
{
    /// <summary>Возвращает имя, которое видят другие устройства в списке комнат.</summary>
    /// <returns>Непустое имя игрока.</returns>
    string GetPlayerName();
}

/// <summary>Имя игрока по умолчанию: имя компьютера; на Android голова подставляет модель устройства.</summary>
public sealed class DefaultPlayerNameProvider : IPlayerNameProvider
{
    /// <inheritdoc />
    public string GetPlayerName()
    {
        var name = Environment.MachineName;
        return string.IsNullOrWhiteSpace(name) || name.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            ? "Игрок"
            : name.Trim();
    }
}
