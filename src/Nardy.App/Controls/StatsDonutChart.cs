using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Point = Avalonia.Point;

namespace Nardy.App.Controls;

/// <summary>
/// Кольцевая диаграмма доли побед (спека 37): дуга побед и дуга поражений вокруг процента.
/// Цвета приходят кистями темы.
/// </summary>
public sealed class StatsDonutChart : Control
{
    /// <summary>Кисть побед.</summary>
    public static readonly StyledProperty<IBrush?> WinsBrushProperty =
        AvaloniaProperty.Register<StatsDonutChart, IBrush?>(nameof(WinsBrush));

    /// <summary>Кисть поражений.</summary>
    public static readonly StyledProperty<IBrush?> LossesBrushProperty =
        AvaloniaProperty.Register<StatsDonutChart, IBrush?>(nameof(LossesBrush));

    /// <summary>Кисть текста процента.</summary>
    public static readonly StyledProperty<IBrush?> TextBrushProperty =
        AvaloniaProperty.Register<StatsDonutChart, IBrush?>(nameof(TextBrush));

    /// <summary>Число побед.</summary>
    public static readonly StyledProperty<int> WinsProperty =
        AvaloniaProperty.Register<StatsDonutChart, int>(nameof(Wins));

    /// <summary>Число поражений.</summary>
    public static readonly StyledProperty<int> LossesProperty =
        AvaloniaProperty.Register<StatsDonutChart, int>(nameof(Losses));

    private const double Inset = 4;
    private const double PercentFontSize = 22;

    static StatsDonutChart()
    {
        AffectsRender<StatsDonutChart>(WinsBrushProperty, LossesBrushProperty, TextBrushProperty, WinsProperty, LossesProperty);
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

    /// <summary>Кисть текста процента.</summary>
    public IBrush? TextBrush
    {
        get => GetValue(TextBrushProperty);
        set => SetValue(TextBrushProperty, value);
    }

    /// <summary>Число побед (для доли).</summary>
    public int Wins
    {
        get => GetValue(WinsProperty);
        set => SetValue(WinsProperty, value);
    }

    /// <summary>Число поражений (для доли).</summary>
    public int Losses
    {
        get => GetValue(LossesProperty);
        set => SetValue(LossesProperty, value);
    }

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        base.Render(context);
        var size = Math.Min(Bounds.Width, Bounds.Height) - (2 * Inset);
        if (size <= 0)
        {
            return;
        }

        var center = new Point(Bounds.Width / 2, Bounds.Height / 2);
        var radius = (size - 12) / 2;
        var thickness = Math.Max(8, radius * 0.28);
        var total = Wins + Losses;
        if (total <= 0)
        {
            return;
        }

        var winsFraction = (double)Wins / total;
        if (LossesBrush is { } losses)
        {
            var pen = new Pen(losses, thickness, lineCap: PenLineCap.Flat);
            if (winsFraction <= 0)
            {
                context.DrawEllipse(null, pen, center, radius, radius);
            }
            else
            {
                DrawArc(context, center, radius, winsFraction, new Pen(losses, thickness, lineCap: PenLineCap.Flat));
            }
        }

        if (WinsBrush is { } wins && Wins > 0)
        {
            if (winsFraction >= 0.999)
            {
                context.DrawEllipse(null, new Pen(wins, thickness, lineCap: PenLineCap.Flat), center, radius, radius);
            }
            else
            {
                DrawArc(context, center, radius, winsFraction, new Pen(wins, thickness, lineCap: PenLineCap.Flat));
            }
        }

        var text = string.Create(CultureInfo.CurrentCulture, $"{(int)Math.Round(winsFraction * 100)}%");
        var formatted = new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Bold), PercentFontSize, TextBrush ?? Brushes.Gray);
        context.DrawText(formatted, new Point(center.X - (formatted.Width / 2), center.Y - (formatted.Height / 2)));
    }

    private static void DrawArc(DrawingContext context, Point center, double radius, double fraction, Pen pen)
    {
        var clamped = Math.Clamp(fraction, 0, 1);
        var startAngle = -Math.PI / 2;
        var endAngle = startAngle + (2 * Math.PI * clamped);
        var startPoint = new Point(center.X + (radius * Math.Cos(startAngle)), center.Y + (radius * Math.Sin(startAngle)));
        var endPoint = new Point(center.X + (radius * Math.Cos(endAngle)), center.Y + (radius * Math.Sin(endAngle)));
        var geometry = new StreamGeometry();
        using (var stream = geometry.Open())
        {
            stream.BeginFigure(startPoint, isFilled: false);
            stream.ArcTo(endPoint, new Size(radius, radius), 0, clamped > 0.5, SweepDirection.Clockwise);
            stream.EndFigure(isClosed: false);
        }

        context.DrawGeometry(null, pen, geometry);
    }
}
