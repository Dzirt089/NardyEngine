using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Nardy.App.Views;

/// <summary>Экран локальной игры по Wi-Fi: создание комнаты, поиск и ручное подключение (этап 26).</summary>
public sealed partial class NetworkLobbyView : UserControl
{
    /// <summary>Создаёт вид.</summary>
    public NetworkLobbyView()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
