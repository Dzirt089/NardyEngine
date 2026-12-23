using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Nardy.App.Views;

/// <summary>Окно «О программе»: версия, обновления и передача ссылки на последний релиз (спека 33).</summary>
public sealed partial class AboutView : UserControl
{
    /// <summary>Создаёт вид.</summary>
    public AboutView()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
