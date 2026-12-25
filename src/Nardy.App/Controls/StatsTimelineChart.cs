using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Nardy.App.Services;
using Point = Avalonia.Point;

namespace Nardy.App.Controls;

/// <summary>
/// График последних исходов партий (спека 37): столбики побед и поражений слева направо от старых к новым.
/// Цвета приходят кистями темы.
/// </summary>
public sealed class StatsTimelineChart : Control
{
    /// <summary>Последние исходы.</summary>
    public static readonly StyledProperty<IReadOnlyList<StatsOutcome>?> OutcomesProperty =
        AvaloniaProperty.Register<StatsTimelineChart, IReadOnlyList<StatsOutcome>?>(nameof(Outcomes));

    /// <summary>Кисть побед.</summary>
    public static readonly StyledProperty<IBrush?> WinBrushProperty =
        AvaloniaProperty.Register<StatsTimelineChart, IBrush?>(nameof(WinBrush));

    /// <summary>Кисть поражений.</summary>
    public static readonly StyledProperty<IBrush?> LossBrushProperty =
        AvaloniaProperty.Register<StatsTimelineChart, IBrush?>(nameof(LossBrush));

    /// <summary>Кисть оси.</summary>
    public static readonly StyledProperty<IBrush?> AxisBrushProperty =
        AvaloniaProperty.Register<StatsTimelineChart, IBrush?>(nameof(AxisBrush));

    private const double Inset = 4;
    private const double Gap = 5;
    private const double LossHeightShare = 0.55;

    static StatsTimelineChart()
    {
        AffectsRender<StatsTimelineChart>(OutcomesProperty, WinBrushProperty, LossBrushProperty, AxisBrushProperty);
    }

    /// <summary>Последние исходы.</summary>
    public IReadOnlyList<StatsOutcome>? Outcomes
    {
        get => GetValue(OutcomesProperty);
        set => SetValue(OutcomesProperty, value);
    }

    /// <summary>Кисть побед.</summary>
    public IBrush? WinBrush
    {
        get => GetValue(WinBrushProperty);
        set => SetValue(WinBrushProperty, value);
    }

    /// <summary>Кисть поражений.</summary>
    public IBrush? LossBrush
    {
        get => GetValue(LossBrushProperty);
        set => SetValue(LossBrushProperty, value);
    }

    /// <summary>Кисть оси.</summary>
    public IBrush? AxisBrush
    {
        get => GetValue(AxisBrushProperty);
        set => SetValue(AxisBrushProperty, value);
    }

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        base.Render(context);
        var outcomes = Outcomes;
        var width = Bounds.Width - (2 * Inset);
        var height = Bounds.Height - (2 * Inset);
        if (outcomes is null || outcomes.Count == 0 || width <= 0 || height <= 0)
        {
            return;
        }

        var baseline = Inset + height;
        if (AxisBrush is { } axis)
        {
            context.DrawLine(new Pen(axis, 1), new Point(Inset, baseline), new Point(Inset + width, baseline));
        }

        var slot = width / outcomes.Count;
        var barWidth = Math.Min(28, Math.Max(4, slot - Gap));
        for (var index = 0; index < outcomes.Count; index++)
        {
            var outcome = outcomes[index];
            var brush = outcome.Won ? WinBrush : LossBrush;
            if (brush is null)
            {
                continue;
            }

            var barHeight = outcome.Won ? height : height * LossHeightShare;
            var x = Inset + (index * slot) + ((slot - barWidth) / 2);
            context.DrawRectangle(brush, null, new Rect(x, baseline - barHeight, barWidth, barHeight));
        }
    }
}
