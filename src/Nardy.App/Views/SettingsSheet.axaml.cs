using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Nardy.App.Views;

/// <summary>Содержимое шторки «Настройки» на арене (спека 16, §5).</summary>
public sealed partial class SettingsSheet : UserControl
{
    private const double TwoColumnMinWidth = 620;
    private const double ColumnGap = 8;

    private readonly WrapPanel _cards;

    /// <summary>Создаёт вид.</summary>
    public SettingsSheet()
    {
        AvaloniaXamlLoader.Load(this);
        _cards = this.FindControl<WrapPanel>("Cards")!;
        SizeChanged += OnSheetSizeChanged;
    }

    private void OnSheetSizeChanged(object? sender, SizeChangedEventArgs e) => UpdateColumns(e.NewSize.Width);

    private void UpdateColumns(double width)
    {
        if (width <= 0)
        {
            return;
        }

        // В горизонтальной шторке карточки идут в две колонки, в портрете — в одну.
        _cards.ItemWidth = width >= TwoColumnMinWidth ? (width - ColumnGap) / 2 : width;
    }
}
