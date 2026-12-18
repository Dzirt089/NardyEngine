using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Nardy.App.Views;

/// <summary>Содержимое шторки «Подробности» на арене: соперник и статистика (спека 16, §5).</summary>
public sealed partial class DetailsSheet : UserControl
{
    /// <summary>Создаёт вид.</summary>
    public DetailsSheet()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
