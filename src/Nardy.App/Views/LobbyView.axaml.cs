using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Nardy.App.Views;

/// <summary>Лобби: вариант, уровень, цвет, тема и кнопка «Играть»; состояние и команды берёт из <c>MainViewModel</c> (спека 16, §3).</summary>
public sealed partial class LobbyView : UserControl
{
    /// <summary>Создаёт вид.</summary>
    public LobbyView()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
