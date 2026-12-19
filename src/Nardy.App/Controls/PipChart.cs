using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Nardy.App.ViewModels;
using Point = Avalonia.Point;

namespace Nardy.App.Controls;

/// <summary>
/// График пипсов по ходам в карточке итога (спека 19): две линии — человек и соперник; ниже — ближе к финишу.
/// Цвета приходят кистями темы (ThemeBrushes), своих цветов у контрола нет.
/// </summary>
public sealed class PipChart : Control
{
    /// <summary>Точки графика.</summary>
    public static readonly StyledProperty<IReadOnlyList<PipSample>?> SamplesProperty =
        AvaloniaProperty.Register<PipChart, IReadOnlyList<PipSample>?>(nameof(Samples));

    /// <summary>Кисть линии человека.</summary>
    public static readonly StyledProperty<IBrush?> HumanBrushProperty =
        AvaloniaProperty.Register<PipChart, IBrush?>(nameof(HumanBrush));

    /// <summary>Кисть линии соперника.</summary>
    public static readonly StyledProperty<IBrush?> OpponentBrushProperty =
        AvaloniaProperty.Register<PipChart, IBrush?>(nameof(OpponentBrush));

    /// <summary>Кисть осей.</summary>
    public static readonly StyledProperty<IBrush?> AxisBrushProperty =
        AvaloniaProperty.Register<PipChart, IBrush?>(nameof(AxisBrush));

    private const double LineThickness = 2.5;
    private const double AxisThickness = 1;
    private const double Inset = 3;
    private const int MinimumPoints = 2;

    static PipChart()
    {
        AffectsRender<PipChart>(SamplesProperty, HumanBrushProperty, OpponentBrushProperty, AxisBrushProperty);
    }

    /// <summary>Точки графика.</summary>
    public IReadOnlyList<PipSample>? Samples
    {
        get => GetValue(SamplesProperty);
        set => SetValue(SamplesProperty, value);
    }

    /// <summary>Кисть линии человека.</summary>
    public IBrush? HumanBrush
    {
        get => GetValue(HumanBrushProperty);
        set => SetValue(HumanBrushProperty, value);
    }

    /// <summary>Кисть линии соперника.</summary>
    public IBrush? OpponentBrush
    {
        get => GetValue(OpponentBrushProperty);
        set => SetValue(OpponentBrushProperty, value);
    }

    /// <summary>Кисть осей.</summary>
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
        var samples = Samples;
        var width = Bounds.Width - (2 * Inset);
        var height = Bounds.Height - (2 * Inset);
        if (samples is null || samples.Count < MinimumPoints || width <= 0 || height <= 0)
        {
            return;
        }

        if (AxisBrush is { } axis)
        {
            var pen = new Pen(axis, AxisThickness);
            context.DrawLine(pen, new Point(Inset, Inset + height), new Point(Inset + width, Inset + height));
            context.DrawLine(pen, new Point(Inset, Inset), new Point(Inset, Inset + height));
        }

        var top = Math.Max(1, samples.Max(sample => Math.Max(sample.Human, sample.Opponent)));
        DrawSeries(context, samples, OpponentBrush, sample => sample.Opponent, top, width, height);
        DrawSeries(context, samples, HumanBrush, sample => sample.Human, top, width, height);
    }

    private static void DrawSeries(
        DrawingContext context,
        IReadOnlyList<PipSample> samples,
        IBrush? brush,
        Func<PipSample, int> value,
        int top,
        double width,
        double height)
    {
        if (brush is null)
        {
            return;
        }

        var step = width / (samples.Count - 1);
        var geometry = new StreamGeometry();
        using (var stream = geometry.Open())
        {
            for (var index = 0; index < samples.Count; index++)
            {
                var point = new Point(Inset + (index * step), Inset + height - (value(samples[index]) * height / top));
                if (index == 0)
                {
                    stream.BeginFigure(point, isFilled: false);
                }
                else
                {
                    stream.LineTo(point);
                }
            }

            stream.EndFigure(isClosed: false);
        }

        context.DrawGeometry(null, new Pen(brush, LineThickness, lineJoin: PenLineJoin.Round), geometry);
    }
}
