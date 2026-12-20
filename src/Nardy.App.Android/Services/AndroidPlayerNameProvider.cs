using Android.OS;
using Nardy.App.Services;

namespace Nardy.App.Android.Services;

/// <summary>Имя игрока Android: модель устройства (например, BTK-W09) вместо «localhost» из Environment.MachineName.</summary>
public sealed class AndroidPlayerNameProvider : IPlayerNameProvider
{
    /// <inheritdoc />
    public string GetPlayerName()
    {
        var model = Build.Model;
        return string.IsNullOrWhiteSpace(model) ? "Игрок" : model.Trim();
    }
}
