using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Nardy.App.Views;

/// <summary>Экран подробной статистики (спека 37); логика и сводка — в <see cref="ViewModels.MainViewModel"/>.</summary>
public sealed partial class StatsView : UserControl
{
    /// <summary>Создаёт вид.</summary>
    public StatsView()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
