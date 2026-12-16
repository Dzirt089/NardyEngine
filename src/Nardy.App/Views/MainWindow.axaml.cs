using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Nardy.App.Views;

/// <summary>Главное окно Desktop: оболочка вокруг <see cref="GameScreen"/>. Содержимое наследует DataContext окна.</summary>
public sealed partial class MainWindow : Window
{
    /// <summary>Создаёт окно.</summary>
    public MainWindow()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
