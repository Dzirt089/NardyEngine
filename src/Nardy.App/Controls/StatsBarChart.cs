using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Nardy.App.Services;
using Point = Avalonia.Point;

namespace Nardy.App.Controls;

/// <summary>
/// Горизонтальная столбчатая диаграмма статистики (спека 37): категория, победы и поражения одной полосой.
/// Цвета приходят кистями темы; контрол ничего не знает о правилах и партиях.
/// </summary>
public sealed class StatsBarChart : Control
{
    /// <summary>Строки диаграммы.</summary>
    public static readonly StyledProperty<IReadOnlyList<StatsBarItem>?> ItemsProperty =
        AvaloniaProperty.Register<StatsBarChart, IReadOnlyList<StatsBarItem>?>(nameof(Items));

    /// <summary>Кисть побед.</summary>
    public static readonly StyledProperty<IBrush?> WinsBrushProperty =
        AvaloniaProperty.Register<StatsBarChart, IBrush?>(nameof(WinsBrush));

    /// <summary>Кисть поражений.</summary>
    public static readonly StyledProperty<IBrush?> LossesBrushProperty =
        AvaloniaProperty.Register<StatsBarChart, IBrush?>(nameof(LossesBrush));

    /// <summary>Кисть подписей.</summary>
    public static readonly StyledProperty<IBrush?> LabelBrushProperty =
        AvaloniaProperty.Register<StatsBarChart, IBrush?>(nameof(LabelBrush));

    private const double Inset = 4;
    private const double BarHeight = 14;
    private const double ValueWidth = 52;
    private const double LabelFontSize = 12;
    private const double ValueFontSize = 12;

    static StatsBarChart()
    {
        AffectsRender<StatsBarChart>(ItemsProperty, WinsBrushProperty, LossesBrushProperty, LabelBrushProperty);
    }

    /// <summary>Строки диаграммы.</summary>
    public IReadOnlyList<StatsBarItem>? Items
    {
        get => GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }

    /// <summary>Кисть побед.</summary>
    public IBrush? WinsBrush
    {
        get => GetValue(WinsBrushProperty);
        set => SetValue(WinsBrushProperty, value);
    }

    /// <summary>Кисть поражений.</summary>
    public IBrush? LossesBrush
    {
        get => GetValue(LossesBrushProperty);
        set => SetValue(LossesBrushProperty, value);
    }

    /// <summary>Кисть подписей.</summary>
    public IBrush? LabelBrush
    {
        get => GetValue(LabelBrushProperty);
        set => SetValue(LabelBrushProperty, value);
    }

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        base.Render(context);
        var items = Items;
        var width = Bounds.Width - (2 * Inset);
        var height = Bounds.Height - (2 * Inset);
        if (items is null || items.Count == 0 || width <= 0 || height <= 0)
        {
            return;
        }

        var rowHeight = height / items.Count;
        // Спека 42: подписи уровней длинные — колонка шире, а текст обрезается многоточием и не заходит на полосу.
        var labelWidth = Math.Clamp(width * 0.45, 80, 200);
        var barX = Inset + labelWidth + 6;
        var barWidth = Math.Max(12, width - labelWidth - ValueWidth - 14);
        var maxGames = Math.Max(1, items.Max(item => item.Games));
        var labelBrush = LabelBrush ?? Brushes.Gray;
        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];
            var centerY = Inset + (index * rowHeight) + (rowHeight / 2);
            var label = new FormattedText(item.Label, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Typeface.Default, LabelFontSize, labelBrush)
            {
                MaxTextWidth = Math.Max(1, labelWidth - 8),
                MaxLineCount = 1,
                Trimming = TextTrimming.CharacterEllipsis,
            };
            context.DrawText(label, new Point(Inset, centerY - (label.Height / 2)));

            var totalWidth = barWidth * item.Games / maxGames;
            var winsWidth = item.Games == 0 ? 0 : totalWidth * item.Wins / item.Games;
            var top = centerY - (BarHeight / 2);
            if (WinsBrush is { } wins && winsWidth > 0)
            {
                context.DrawRectangle(wins, null, new Rect(barX, top, winsWidth, BarHeight));
            }

            if (LossesBrush is { } losses && totalWidth - winsWidth > 0)
            {
                context.DrawRectangle(losses, null, new Rect(barX + winsWidth, top, totalWidth - winsWidth, BarHeight));
            }

            var value = new FormattedText(item.Summary, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Typeface.Default, ValueFontSize, labelBrush);
            context.DrawText(value, new Point(barX + barWidth + 8, centerY - (value.Height / 2)));
        }
    }
}
