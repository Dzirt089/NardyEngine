using System.Globalization;
using Nardy.App.ViewModels;
using SkiaSharp;

namespace Nardy.App.Controls;

/// <summary>
/// Рисует доску на <see cref="SKCanvas"/>. Один и тот же код работает в окне (через <see cref="BoardView"/>) и в PNG (режим --render).
/// Правил не знает: рисует только <see cref="BoardSnapshot"/> (backend.md §6). Анимаций нет: смена кадров и подсветка.
/// </summary>
public static class BoardPainter
{
    private const float LabelTextRatio = 0.7f;
    private const float StrokeWidth = 2f;
    private const float HighlightStrokeWidth = 5f;
    private const float RingStrokeWidth = 4f;
    private const float RingGap = 3f;
    private const byte TargetAlpha = 110;
    private const byte LastMoveAlpha = 85;
    private const byte UsedDieAlpha = 90;
    private const float DieCornerRadius = 8f;
    private const float PipRadiusRatio = 0.09f;
    private const float StackLabelRatio = 0.9f;
    private const float HomeSlotFill = 0.8f;
    private const float HomeInset = 6f;
    private const float HalfDivisor = 2f;
    private const float TextBaselineRatio = 0.35f;
    private const float TrayCountRatio = 0.42f;
    private const float TrayCountGap = 4f;

    /// <summary>Рисует доску целиком.</summary>
    /// <param name="canvas">Холст; начало координат — левый верхний угол области.</param>
    /// <param name="width">Ширина области.</param>
    /// <param name="height">Высота области.</param>
    /// <param name="snapshot">Что рисовать.</param>
    /// <param name="palette">Цвета; по умолчанию светлая палитра.</param>
    /// <param name="flight">Летящая шашка кадра анимации; <see langword="null"/> — без анимации.</param>
    public static void Paint(SKCanvas canvas, float width, float height, BoardSnapshot snapshot, BoardPalette? palette = null, CheckerFlight? flight = null)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(snapshot);

        var colors = palette ?? BoardPalette.Light;
        var layout = new BoardLayout(width, height);
        // Не canvas.Clear: Clear в Skia игнорирует клип и заливает фоном всё окно, а не только область доски.
        using (var background = new SKPaint { Color = colors.Background, IsAntialias = false })
        {
            canvas.DrawRect(new SKRect(0, 0, width, height), background);
        }

        DrawField(canvas, layout, colors);

        for (var number = 1; number <= Point.Count; number++)
        {
            DrawPoint(canvas, layout, snapshot, colors, number);
        }

        DrawBar(canvas, layout, snapshot, colors);
        DrawHome(canvas, layout, snapshot, colors);
        DrawDice(canvas, layout, snapshot, colors);
        if (flight is not null)
        {
            DrawFlight(canvas, layout, colors, flight);
        }
    }

    private static void DrawFlight(SKCanvas canvas, BoardLayout layout, BoardPalette colors, CheckerFlight flight)
    {
        var start = EndpointCenter(layout, flight.From);
        var end = EndpointCenter(layout, flight.To);
        var progress = Math.Clamp(flight.Progress, 0f, 1f);
        var x = start.X + ((end.X - start.X) * progress);
        var y = start.Y + ((end.Y - start.Y) * progress);
        DrawChecker(canvas, colors, x, y, layout.CheckerRadius, flight.IsWhite ? colors.WhiteChecker : colors.BlackChecker);
    }

    private static SKPoint EndpointCenter(BoardLayout layout, FlightEndpoint endpoint)
    {
        if (endpoint.Place == FlightPlace.Point)
        {
            var column = layout.PointColumn(endpoint.PointNumber);
            var top = BoardLayout.IsTopRow(endpoint.PointNumber);
            var y = top
                ? column.Top + layout.CheckerRadius + (2 * layout.CheckerRadius * endpoint.StackIndex)
                : column.Bottom - layout.CheckerRadius - (2 * layout.CheckerRadius * endpoint.StackIndex);
            return new SKPoint(column.MidX, y);
        }

        if (endpoint.Place == FlightPlace.Bar)
        {
            var bar = layout.BarRect;
            return new SKPoint(bar.MidX, bar.MidY);
        }

        var home = layout.HomeRect;
        return new SKPoint(home.MidX, home.MidY);
    }

    private static void DrawField(SKCanvas canvas, BoardLayout layout, BoardPalette colors)
    {
        using var fill = new SKPaint { Color = colors.Field, IsAntialias = true };
        var field = new SKRect(layout.Margin, layout.Top, layout.Width - layout.Margin, layout.Bottom);
        canvas.DrawRect(field, fill);
    }

    private static void DrawPoint(SKCanvas canvas, BoardLayout layout, BoardSnapshot snapshot, BoardPalette colors, int number)
    {
        var column = layout.PointColumn(number);
        var top = BoardLayout.IsTopRow(number);
        var dark = (BoardLayout.ColumnIndex(number) + (top ? 0 : 1)) % 2 == 0;

        using (var fill = new SKPaint { Color = dark ? colors.DarkTriangle : colors.LightTriangle, IsAntialias = true })
        using (var path = new SKPath())
        {
            var apexY = top ? column.Bottom : column.Top;
            var baseY = top ? column.Top : column.Bottom;
            path.MoveTo(column.Left, baseY);
            path.LineTo(column.Right, baseY);
            path.LineTo(column.MidX, apexY);
            path.Close();
            canvas.DrawPath(path, fill);
        }

        if (snapshot.LastMovePoints.Contains(number))
        {
            using var lastMove = new SKPaint { Color = colors.LastMove.WithAlpha(LastMoveAlpha), IsAntialias = true };
            canvas.DrawRect(column, lastMove);
        }

        if (snapshot.TargetPoints.Contains(number))
        {
            using var target = new SKPaint { Color = colors.Target.WithAlpha(TargetAlpha), IsAntialias = true };
            canvas.DrawRect(column, target);
        }

        if (snapshot.SelectedPoint == number)
        {
            using var selected = new SKPaint
            {
                Color = colors.Selected,
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = HighlightStrokeWidth,
            };
            canvas.DrawRect(column, selected);
        }

        DrawPointLabel(canvas, layout, colors, column, top, number);

        var white = snapshot.WhiteCheckers[number - 1];
        var black = snapshot.BlackCheckers[number - 1];
        var count = Math.Max(white, black);
        if (count > 0)
        {
            var isWhite = white > 0;
            var edge = top ? column.Top : column.Bottom;
            DrawStack(canvas, layout, colors, column.MidX, edge, top ? 1 : -1, count, isWhite, snapshot.SelectedPoint == number);
        }
    }

    private static void DrawPointLabel(SKCanvas canvas, BoardLayout layout, BoardPalette colors, SKRect column, bool top, int number)
    {
        using var paint = new SKPaint
        {
            Color = colors.Label,
            IsAntialias = true,
            TextSize = layout.LabelStrip * LabelTextRatio,
            TextAlign = SKTextAlign.Center,
        };
        var y = top ? column.Top - (layout.LabelStrip * (1 - LabelTextRatio)) : column.Bottom + (layout.LabelStrip * LabelTextRatio);
        canvas.DrawText(number.ToString(CultureInfo.InvariantCulture), column.MidX, y, paint);
    }

    /// <summary>Рисует стопку; при числе шашек больше пяти сверху пишется число. Выбранная стопка получает кольцо на верхней шашке.</summary>
    private static void DrawStack(
        SKCanvas canvas,
        BoardLayout layout,
        BoardPalette colors,
        float centerX,
        float edgeY,
        int direction,
        int count,
        bool isWhite,
        bool ringOnTop)
    {
        var radius = layout.CheckerRadius;
        var visible = Math.Min(count, BoardLayout.MaxVisibleStack);
        var color = isWhite ? colors.WhiteChecker : colors.BlackChecker;
        float centerY = 0;
        for (var i = 0; i < visible; i++)
        {
            centerY = edgeY + (direction * (radius + (i * 2 * radius)));
            DrawChecker(canvas, colors, centerX, centerY, radius, color);
        }

        if (count > BoardLayout.MaxVisibleStack)
        {
            using var paint = new SKPaint
            {
                Color = isWhite ? colors.DiePip : colors.WhiteChecker,
                IsAntialias = true,
                TextSize = radius * StackLabelRatio,
                TextAlign = SKTextAlign.Center,
            };
            canvas.DrawText(count.ToString(CultureInfo.InvariantCulture), centerX, centerY + (radius * TextBaselineRatio), paint);
        }

        if (ringOnTop)
        {
            using var ring = new SKPaint
            {
                Color = colors.Selected,
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = RingStrokeWidth,
            };
            canvas.DrawCircle(centerX, centerY, radius + RingGap, ring);
        }
    }

    private static void DrawChecker(SKCanvas canvas, BoardPalette colors, float x, float y, float radius, SKColor color)
    {
        using var fill = new SKPaint { Color = color, IsAntialias = true };
        using var outline = new SKPaint
        {
            Color = colors.CheckerOutline,
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = StrokeWidth,
        };
        canvas.DrawCircle(x, y, radius, fill);
        canvas.DrawCircle(x, y, radius, outline);
    }

    private static void DrawBar(SKCanvas canvas, BoardLayout layout, BoardSnapshot snapshot, BoardPalette colors)
    {
        var bar = layout.BarRect;
        using (var fill = new SKPaint { Color = colors.Bar, IsAntialias = true })
        {
            canvas.DrawRect(bar, fill);
        }

        if (snapshot.BarSelected)
        {
            using var selected = new SKPaint
            {
                Color = colors.Selected,
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = HighlightStrokeWidth,
            };
            canvas.DrawRect(bar, selected);
        }

        var middle = bar.MidY;
        if (snapshot.WhiteBar > 0)
        {
            DrawStack(canvas, layout, colors, bar.MidX, middle, 1, snapshot.WhiteBar, true, snapshot.BarSelected && snapshot.HumanIsWhite);
        }

        if (snapshot.BlackBar > 0)
        {
            DrawStack(canvas, layout, colors, bar.MidX, middle, -1, snapshot.BlackBar, false, snapshot.BarSelected && !snapshot.HumanIsWhite);
        }
    }

    private static void DrawHome(SKCanvas canvas, BoardLayout layout, BoardSnapshot snapshot, BoardPalette colors)
    {
        var home = layout.HomeRect;
        using (var fill = new SKPaint { Color = colors.Tray, IsAntialias = true })
        {
            canvas.DrawRect(home, fill);
        }

        if (snapshot.HomeIsTarget)
        {
            using var target = new SKPaint { Color = colors.Target.WithAlpha(TargetAlpha), IsAntialias = true };
            canvas.DrawRect(home, target);
        }

        var half = home.Height / HalfDivisor;
        DrawHomeStack(canvas, colors, new SKRect(home.Left, home.Top, home.Right, home.Top + half), snapshot.BlackHome, colors.BlackChecker, false);
        DrawHomeStack(canvas, colors, new SKRect(home.Left, home.Top + half, home.Right, home.Bottom), snapshot.WhiteHome, colors.WhiteChecker, true);
        DrawTrayCount(canvas, layout, colors, home.MidX, home.Top + half - TrayCountGap, snapshot.BlackHome);
        DrawTrayCount(canvas, layout, colors, home.MidX, home.Top + half + TrayCountGap + (layout.ColumnWidth * TrayCountRatio), snapshot.WhiteHome);
    }

    private static void DrawTrayCount(SKCanvas canvas, BoardLayout layout, BoardPalette colors, float x, float baseline, int count)
    {
        if (count == 0)
        {
            return;
        }

        using var paint = new SKPaint
        {
            Color = colors.Label,
            IsAntialias = true,
            TextSize = layout.ColumnWidth * TrayCountRatio,
            TextAlign = SKTextAlign.Center,
        };
        canvas.DrawText(count.ToString(CultureInfo.InvariantCulture), x, baseline, paint);
    }

    private static void DrawHomeStack(SKCanvas canvas, BoardPalette colors, SKRect area, int count, SKColor color, bool fromBottom)
    {
        var slot = (area.Height - (2 * HomeInset)) / Board.CheckersPerPlayer;
        using var fill = new SKPaint { Color = color, IsAntialias = true };
        using var outline = new SKPaint
        {
            Color = colors.CheckerOutline,
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1f,
        };

        for (var i = 0; i < count; i++)
        {
            var y = fromBottom ? area.Bottom - HomeInset - ((i + 1) * slot) : area.Top + HomeInset + (i * slot);
            var rect = new SKRect(area.Left + HomeInset, y, area.Right - HomeInset, y + (slot * HomeSlotFill));
            canvas.DrawRect(rect, fill);
            canvas.DrawRect(rect, outline);
        }
    }

    private static void DrawDice(SKCanvas canvas, BoardLayout layout, BoardSnapshot snapshot, BoardPalette colors)
    {
        for (var i = 0; i < snapshot.Dice.Count; i++)
        {
            var die = snapshot.Dice[i];
            var rect = layout.DieRect(i, snapshot.Dice.Count);
            var alpha = die.Used ? UsedDieAlpha : byte.MaxValue;
            using var fill = new SKPaint { Color = colors.DieFace.WithAlpha(alpha), IsAntialias = true };
            using var outline = new SKPaint
            {
                Color = colors.DieOutline.WithAlpha(alpha),
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = StrokeWidth,
            };
            using var pip = new SKPaint { Color = colors.DiePip.WithAlpha(alpha), IsAntialias = true };
            canvas.DrawRoundRect(rect, DieCornerRadius, DieCornerRadius, fill);
            canvas.DrawRoundRect(rect, DieCornerRadius, DieCornerRadius, outline);

            var pipRadius = rect.Width * PipRadiusRatio;
            foreach (var (x, y) in DiePips.Positions(die.Value))
            {
                canvas.DrawCircle(rect.Left + (rect.Width * x), rect.Top + (rect.Height * y), pipRadius, pip);
            }
        }
    }
}
