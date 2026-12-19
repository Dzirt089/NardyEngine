using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Nardy.App.Views;

/// <summary>Меню приложения: возврат на главную, настройки, «О программе» и выход (спека 24).</summary>
public sealed partial class MenuView : UserControl
{
    /// <summary>Создаёт вид.</summary>
    public MenuView()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
