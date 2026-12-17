using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Nardy.App.Views;

/// <summary>
/// Панель партии: статус, кубики, действия, «Подробности» и «Настройки партии». Общая для широкой раскладки
/// (панель справа) и портретной (панель под доской); состояние и команды берёт из <c>MainViewModel</c>.
/// </summary>
public sealed partial class GamePanel : UserControl
{
    /// <summary>Создаёт панель.</summary>
    public GamePanel()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
