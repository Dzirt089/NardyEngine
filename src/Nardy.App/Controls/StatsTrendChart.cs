using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Nardy.App.Services;
using Point = Avalonia.Point;

namespace Nardy.App.Controls;

/// <summary>
/// Линейный график накопительной доли побед (спека 39): сетка 0/50/100 % и линия с точками по партиям.
/// Цвета приходят кистями темы.
/// </summary>
public sealed class StatsTrendChart : Control
{
    /// <summary>Точки графика.</summary>
    public static readonly StyledProperty<IReadOnlyList<StatsTrendPoint>?> PointsProperty =
        AvaloniaProperty.Register<StatsTrendChart, IReadOnlyList<StatsTrendPoint>?>(nameof(Points));

    /// <summary>Кисть линии.</summary>
    public static readonly StyledProperty<IBrush?> LineBrushProperty =
        AvaloniaProperty.Register<StatsTrendChart, IBrush?>(nameof(LineBrush));

    /// <summary>Кисть сетки и осей.</summary>
    public static readonly StyledProperty<IBrush?> AxisBrushProperty =
        AvaloniaProperty.Register<StatsTrendChart, IBrush?>(nameof(AxisBrush));

    /// <summary>Кисть подписей процентов.</summary>
    public static readonly StyledProperty<IBrush?> LabelBrushProperty =
        AvaloniaProperty.Register<StatsTrendChart, IBrush?>(nameof(LabelBrush));

    private const double Inset = 4;
    private const double LabelWidth = 38;
    private const double LineThickness = 2.5;
    private const double DotRadius = 2.5;
    private const double LabelFontSize = 11;

    static StatsTrendChart()
    {
        AffectsRender<StatsTrendChart>(PointsProperty, LineBrushProperty, AxisBrushProperty, LabelBrushProperty);
    }

    /// <summary>Точки графика.</summary>
    public IReadOnlyList<StatsTrendPoint>? Points
    {
        get => GetValue(PointsProperty);
        set => SetValue(PointsProperty, value);
    }

    /// <summary>Кисть линии.</summary>
    public IBrush? LineBrush
    {
        get => GetValue(LineBrushProperty);
        set => SetValue(LineBrushProperty, value);
    }

    /// <summary>Кисть сетки и осей.</summary>
    public IBrush? AxisBrush
    {
        get => GetValue(AxisBrushProperty);
        set => SetValue(AxisBrushProperty, value);
    }

    /// <summary>Кисть подписей процентов.</summary>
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
        var points = Points;
        var plotLeft = Inset + LabelWidth;
        var plotRight = Bounds.Width - Inset;
        var plotTop = Inset;
        var plotBottom = Bounds.Height - Inset;
        var plotWidth = plotRight - plotLeft;
        var plotHeight = plotBottom - plotTop;
        if (points is null || points.Count == 0 || plotWidth <= 0 || plotHeight <= 0)
        {
            return;
        }

        var axisBrush = AxisBrush ?? Brushes.Gray;
        var labelBrush = LabelBrush ?? Brushes.Gray;
        var axisPen = new Pen(axisBrush, 1);
        foreach (var percent in new[] { 100, 50, 0 })
        {
            var y = plotTop + ((1 - (percent / 100.0)) * plotHeight);
            context.DrawLine(axisPen, new Point(plotLeft, y), new Point(plotRight, y));
            var label = new FormattedText(
                string.Create(CultureInfo.InvariantCulture, $"{percent}%"),
                CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                Typeface.Default,
                LabelFontSize,
                labelBrush);
            context.DrawText(label, new Point(Inset, y - (label.Height / 2)));
        }

        if (LineBrush is not { } lineBrush)
        {
            return;
        }

        var step = points.Count > 1 ? plotWidth / (points.Count - 1) : 0;
        Point Position(int index)
        {
            var percent = Math.Clamp(points[index].WinRatePercent, 0, 100);
            var x = points.Count > 1 ? plotLeft + (index * step) : plotLeft + (plotWidth / 2);
            var y = plotTop + ((1 - (percent / 100.0)) * plotHeight);
            return new Point(x, y);
        }

        if (points.Count > 1)
        {
            var geometry = new StreamGeometry();
            using (var stream = geometry.Open())
            {
                var first = Position(0);
                stream.BeginFigure(first, isFilled: false);
                for (var index = 1; index < points.Count; index++)
                {
                    stream.LineTo(Position(index));
                }

                stream.EndFigure(isClosed: false);
            }

            context.DrawGeometry(null, new Pen(lineBrush, LineThickness, lineJoin: PenLineJoin.Round), geometry);
        }

        for (var index = 0; index < points.Count; index++)
        {
            context.DrawEllipse(lineBrush, null, Position(index), DotRadius, DotRadius);
        }
    }
}
