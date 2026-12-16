using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Nardy.App.Views;

/// <summary>
/// Единый вид партии для всех голов: доска, панель управления и статус. Логики и состояния игры нет —
/// всё в <c>MainViewModel</c> (backend.md §6). Desktop кладёт вид в окно, Android — единственным видом приложения.
/// </summary>
public sealed partial class GameScreen : UserControl
{
    /// <summary>Создаёт вид.</summary>
    public GameScreen()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
