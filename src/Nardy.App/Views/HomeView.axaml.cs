using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Nardy.App.Views;

/// <summary>Главный экран приложения: выбор режима карточками, привязанными к командам <c>MainViewModel</c> (спека 24).</summary>
public sealed partial class HomeView : UserControl
{
    /// <summary>Создаёт вид.</summary>
    public HomeView()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
