using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Nardy.App.Views;

/// <summary>Содержимое шторки «Настройки» на арене (спека 16, §5).</summary>
public sealed partial class SettingsSheet : UserControl
{
    /// <summary>Создаёт вид.</summary>
    public SettingsSheet()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
