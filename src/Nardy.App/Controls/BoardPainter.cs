using System.Globalization;
using Nardy.App.ViewModels;
using SkiaSharp;

namespace Nardy.App.Controls;

/// <summary>
/// Рисует доску на <see cref="SKCanvas"/>. Один и тот же код работает в окне (через <see cref="BoardView"/>) и в PNG (режим --render).
/// Правил не знает: рисует только <see cref="BoardSnapshot"/> (backend.md §6). Времени не знает: кадр анимации
/// (летящая шашка, бросок кубиков) приходит параметром; без него рисуется покой — так работает --render.
/// Псевдо-3D (D-020): свет сверху-слева, статика (рама, сукно, пункты) кэшируется в <see cref="BoardStaticLayer"/>,
/// поверх неё каждый кадр рисуются подсветки, объёмные шашки и кубики.
/// </summary>
public static class BoardPainter
{
    private const float LabelTextRatio = 0.7f;
    private const float LabelTextBaselineRatio = 0.84f;
    private const float StrokeWidth = 2f;
    private const float HighlightStrokeWidth = 5f;
    private const float RingStrokeWidth = 4f;
    private const float RingGap = 3f;
    private const float MovableRingStrokeWidth = 3f;
    private const byte TargetAlpha = 90;
    private const byte LastMoveAlpha = 70;
    private const byte UsedDieAlpha = 90;
    private const float DieCornerRatio = 0.16f;
    // Толщина боковых граней кубика в долях стороны: видны правая и нижняя грани (свет сверху-слева).
    private const float DieDepthRatio = 0.14f;
    private const float DieSideShiftRatio = 0.5f;
    private const float DieTumbleDepth = 0.12f;
    private const float DieLiftScale = 0.55f;
    private const float DieShadowBlurRatio = 0.08f;
    private const float DieShadowLiftFade = 0.6f;
    private const float DieGlossHeight = 0.45f;
    private const byte DieGlossAlpha = 90;
    private const float DieFaceShadeMix = 0.06f;
    private const float PipRadiusRatio = 0.09f;
    private const float StackLabelRatio = 0.9f;
    private const float HomeSlotFill = 0.8f;
    private const float HomeInset = 6f;
    private const float HalfDivisor = 2f;
    private const float TextBaselineRatio = 0.35f;
    private const float TrayCountRatio = 0.42f;
    private const float TrayCountGap = 4f;

    // Рама: отступ от края области, скругление и ширина фаски — в долях поля Margin.
    private const float FrameInsetRatio = 0.25f;
    private const float FrameCornerRatio = 1.1f;
    private const float FrameBevelRatio = 0.3f;
    private const float InnerShadowRatio = 0.9f;
    private const float InnerShadowBlurRatio = 0.45f;
    private const int GrainLines = 36;
    private const byte GrainAlpha = 14;
    private const float GrainWave = 0.6f;
    private const float GrainFrequency = 7f;
    private const float FeltLightRadius = 1.15f;
    private const float FeltMiddleStop = 0.45f;
    private const float PointBaseLighten = 0.12f;
    private const float PointApexDarken = 0.14f;
    private const float PointEdgeWidth = 1f;
    private const float BarEdgeShade = 0.18f;

    // Шашка: тень сдвинута вниз-вправо от света, бок виден снизу, блик сверху-слева, канавка у края.
    private const float CheckerShadowShiftX = 0.12f;
    private const float CheckerShadowShiftY = 0.22f;
    private const float CheckerShadowSpread = 1.18f;
    private const float CheckerShadowCore = 0.55f;
    private const float CheckerEdgeDepth = 0.1f;
    private const float CheckerEdgeDarken = 0.35f;
    private const float CheckerHighlightX = -0.35f;
    private const float CheckerHighlightY = -0.4f;
    private const float CheckerHighlightRadius = 1.45f;
    private const float CheckerHighlightLighten = 0.28f;
    private const float CheckerRimDarken = 0.18f;
    private const float CheckerMiddleStop = 0.5f;
    private const float CheckerGrooveRatio = 0.76f;
    private const float CheckerGrooveWidth = 0.06f;
    private const float CheckerGrooveDarken = 0.2f;
    private const byte CheckerGrooveAlpha = 150;
    private const byte CheckerOutlineAlpha = 200;
    private const float CheckerOutlineWidth = 1.5f;
    private const float RaisedLift = 0.18f;
    private const float FlightLift = 0.35f;

    /// <summary>На сколько шашка крупнее в верхней точке дуги полёта (доля радиуса).</summary>
    private const float FlightGrowth = 0.1f;

    /// <summary>На сколько поднятая шашка крупнее в покое перетаскивания (доля радиуса, спека 21, §3).</summary>
    private const float DraggedGrowth = 0.06f;

    // Маркер последнего хода: точка у острия пункта (у основания стоят шашки и закрыли бы её).
    private const float LastMoveMarkerPosition = 0.88f;
    private const float LastMoveMarkerRadius = 0.14f;
    private const float HintStrokeShare = 0.12f;
    private const float HintHeadShare = 0.4f;
    private const float HintHeadWidthShare = 0.6f;
    private const float HintAnchorShare = 0.55f;
    private const byte HintAlpha = 230;
    private const byte OpponentArrowAlpha = 170;
    private const byte PlannedArrowAlpha = 200;
    private const float BendShare = 0.9f;
    private const float MarkerRingWidth = 1.5f;
    private const float TargetCorner = 4f;

    // Плашка fps отладочной сборки (спека 22, §6): в левом верхнем углу доски, в разметку и ввод не входит.
    private const float DebugFpsMargin = 6f;
    private const float DebugFpsPadding = 6f;
    private const float DebugFpsHeight = 22f;
    private const float DebugFpsTextSize = 14f;
    private const byte DebugFpsBackgroundAlpha = 200;
    private const float DebugFpsBaselineShare = 0.72f;

    /// <summary>Рисует доску целиком.</summary>
    /// <param name="canvas">Холст; начало координат — левый верхний угол области.</param>
    /// <param name="width">Ширина области.</param>
    /// <param name="height">Высота области.</param>
    /// <param name="snapshot">Что рисовать.</param>
    /// <param name="palette">Цвета; по умолчанию светлая палитра.</param>
    /// <param name="flight">Летящая шашка кадра анимации; <see langword="null"/> — без анимации.</param>
    /// <param name="diceThrow">Идущий бросок кубиков; <see langword="null"/> — кубики лежат.</param>
    /// <param name="dragPreview">Поднятая шашка под указателем при перетаскивании; <see langword="null"/> — без перетаскивания.</param>
    /// <param name="debugFps">Строка fps отладочной сборки; <see langword="null"/> или пусто — без плашки.</param>
    public static void Paint(
        SKCanvas canvas,
        float width,
        float height,
        BoardSnapshot snapshot,
        BoardPalette? palette = null,
        CheckerFlight? flight = null,
        DiceThrowState? diceThrow = null,
        DragPreview? dragPreview = null,
        string? debugFps = null)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(snapshot);

        var colors = palette ?? BoardPalette.Light;
        var layout = new BoardLayout(width, height);
        // Не canvas.Clear: Clear в Skia игнорирует клип и заливает фоном всё окно, а не только область доски.
        // Номера пунктов — часть статики: рисуются в кэше, а не каждый кадр.
        BoardStaticLayer.Shared.Draw(canvas, width, height, colors, snapshot.ShowPointNumbers);

        for (var number = 1; number <= Point.Count; number++)
        {
            DrawPoint(canvas, layout, snapshot, colors, number);
        }

        DrawBar(canvas, layout, snapshot, colors);
        DrawHome(canvas, layout, snapshot, colors);
        DrawArrows(canvas, layout, snapshot.OpponentArrows, colors.LastMove, OpponentArrowAlpha);
        DrawArrows(canvas, layout, snapshot.PlannedArrows, colors.LastMove, PlannedArrowAlpha);
        DrawArrows(canvas, layout, snapshot.HintArrows, colors.Hint, HintAlpha);
        DrawDice(canvas, layout, snapshot, colors, diceThrow);
        if (flight is not null)
        {
            DrawFlight(canvas, layout, colors, flight);
        }

        if (dragPreview is { } preview)
        {
            DrawDragged(canvas, layout, colors, preview);
        }

        if (!string.IsNullOrEmpty(debugFps))
        {
            DrawDebugFps(canvas, colors, debugFps);
        }
    }

    private static void DrawDebugFps(SKCanvas canvas, BoardPalette colors, string text)
    {
        using var box = new SKPaint { Color = colors.Background.WithAlpha(DebugFpsBackgroundAlpha), IsAntialias = false };
        using var label = new SKPaint
        {
            Color = colors.PrimaryText,
            IsAntialias = true,
            TextSize = DebugFpsTextSize,
            TextAlign = SKTextAlign.Left,
        };
        var width = label.MeasureText(text) + (DebugFpsPadding * 2);
        var rect = new SKRect(DebugFpsMargin, DebugFpsMargin, DebugFpsMargin + width, DebugFpsMargin + DebugFpsHeight);
        canvas.DrawRect(rect, box);
        canvas.DrawText(text, DebugFpsMargin + DebugFpsPadding, DebugFpsMargin + (DebugFpsHeight * DebugFpsBaselineShare), label);
    }

    /// <summary>Расстояние маркера последнего хода от основания пункта (кромки у рамы).</summary>
    /// <param name="layout">Разметка доски.</param>
    /// <returns>Расстояние в единицах области.</returns>
    public static float LastMoveMarkerOffset(BoardLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        return layout.TriangleHeight * LastMoveMarkerPosition;
    }

    /// <summary>Рисует то, что не зависит от позиции: стол, раму, сукно, пункты, бар, лоток и номера. Вызывает <see cref="BoardStaticLayer"/>.</summary>
    /// <param name="canvas">Холст слоя.</param>
    /// <param name="layout">Разметка доски.</param>
    /// <param name="colors">Палитра.</param>
    /// <param name="showPointNumbers">Рисовать номера пунктов.</param>
    internal static void PaintStatic(SKCanvas canvas, BoardLayout layout, BoardPalette colors, bool showPointNumbers = true)
    {
        using (var background = new SKPaint { Color = colors.Background, IsAntialias = false })
        {
            canvas.DrawRect(new SKRect(0, 0, layout.Width, layout.Height), background);
        }

        DrawFrame(canvas, layout, colors);
        var field = new SKRect(layout.Margin, layout.Top, layout.Width - layout.Margin, layout.Bottom);
        DrawFelt(canvas, field, colors);
        for (var number = 1; number <= Point.Count; number++)
        {
            DrawTriangle(canvas, layout, colors, number);
        }

        DrawInnerShadow(canvas, field, layout.Margin, colors);
        DrawWood(canvas, layout.BarRect, colors, layout.Margin);
        DrawBarEdges(canvas, layout.BarRect, colors);
        using (var tray = new SKPaint { Color = colors.Tray, IsAntialias = true })
        {
            canvas.DrawRect(layout.HomeRect, tray);
        }

        DrawInnerShadow(canvas, layout.HomeRect, layout.Margin, colors);
        if (showPointNumbers)
        {
            for (var number = 1; number <= Point.Count; number++)
            {
                DrawPointLabel(canvas, layout, colors, layout.PointColumn(number), BoardLayout.IsTopRow(number), number);
            }
        }
    }

    private static void DrawFrame(SKCanvas canvas, BoardLayout layout, BoardPalette colors)
    {
        var inset = layout.Margin * FrameInsetRatio;
        var frame = new SKRect(inset, inset, layout.Width - inset, layout.Height - inset);
        var corner = layout.Margin * FrameCornerRatio;
        DrawWood(canvas, frame, colors, corner);

        var bevel = layout.Margin * FrameBevelRatio;
        var edge = frame;
        edge.Inflate(-bevel / HalfDivisor, -bevel / HalfDivisor);
        using var stroke = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = bevel,
            Shader = SKShader.CreateLinearGradient(
                new SKPoint(frame.Left, frame.Top),
                new SKPoint(frame.Right, frame.Bottom),
                new[] { colors.FrameBevelLight, colors.FrameBevelDark },
                SKShaderTileMode.Clamp),
        };
        canvas.DrawRoundRect(edge, corner, corner, stroke);
    }

    /// <summary>Дерево: диагональный градиент от света и тонкие волнистые волокна.</summary>
    private static void DrawWood(SKCanvas canvas, SKRect area, BoardPalette colors, float corner)
    {
        using (var wood = new SKPaint
        {
            IsAntialias = true,
            Shader = SKShader.CreateLinearGradient(
                new SKPoint(area.Left, area.Top),
                new SKPoint(area.Right, area.Bottom),
                new[] { colors.FrameLight, colors.FrameDark },
                SKShaderTileMode.Clamp),
        })
        {
            canvas.DrawRoundRect(area, corner, corner, wood);
        }

        canvas.Save();
        using (var clip = new SKPath())
        {
            clip.AddRoundRect(area, corner, corner);
            canvas.ClipPath(clip, SKClipOperation.Intersect, true);
        }

        using var grain = new SKPaint
        {
            Color = colors.FrameDark.WithAlpha(GrainAlpha),
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1f,
        };
        var step = area.Height / GrainLines;
        using var path = new SKPath();
        for (var i = 0; i < GrainLines; i++)
        {
            var y = area.Top + ((i + 0.5f) * step);
            var wave = step * GrainWave * MathF.Sin(i * GrainFrequency);
            path.MoveTo(area.Left, y);
            path.CubicTo(area.Left + (area.Width / 3), y + wave, area.Right - (area.Width / 3), y - wave, area.Right, y);
        }

        canvas.DrawPath(path, grain);
        canvas.Restore();
    }

    private static void DrawFelt(SKCanvas canvas, SKRect field, BoardPalette colors)
    {
        var radius = MathF.Sqrt((field.Width * field.Width) + (field.Height * field.Height)) * FeltLightRadius;
        using var felt = new SKPaint
        {
            IsAntialias = true,
            Shader = SKShader.CreateRadialGradient(
                new SKPoint(field.Left, field.Top),
                radius,
                new[] { colors.FieldLight, colors.Field, colors.FieldShade },
                new[] { 0f, FeltMiddleStop, 1f },
                SKShaderTileMode.Clamp),
        };
        canvas.DrawRect(field, felt);
    }

    /// <summary>Внутренняя тень у краёв углублённой области (сукно, лоток): размытая кромка внутри клипа.</summary>
    private static void DrawInnerShadow(SKCanvas canvas, SKRect area, float margin, BoardPalette colors)
    {
        canvas.Save();
        canvas.ClipRect(area, SKClipOperation.Intersect, true);
        var width = margin * InnerShadowRatio;
        var edge = area;
        edge.Inflate(width / HalfDivisor, width / HalfDivisor);
        using var shadow = new SKPaint
        {
            Color = colors.FrameBevelDark,
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = width,
            MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, margin * InnerShadowBlurRatio),
        };
        canvas.DrawRect(edge, shadow);
        canvas.Restore();
    }

    private static void DrawBarEdges(SKCanvas canvas, SKRect bar, BoardPalette colors)
    {
        using var shade = new SKPaint
        {
            IsAntialias = true,
            Shader = SKShader.CreateLinearGradient(
                new SKPoint(bar.Left, bar.Top),
                new SKPoint(bar.Right, bar.Top),
                new[] { colors.FrameBevelDark, SKColors.Transparent, SKColors.Transparent, colors.FrameBevelDark },
                new[] { 0f, BarEdgeShade, 1f - BarEdgeShade, 1f },
                SKShaderTileMode.Clamp),
        };
        canvas.DrawRect(bar, shade);
    }

    private static void DrawTriangle(SKCanvas canvas, BoardLayout layout, BoardPalette colors, int number)
    {
        var column = layout.PointColumn(number);
        var top = BoardLayout.IsTopRow(number);
        var dark = (BoardLayout.ColumnIndex(number) + (top ? 0 : 1)) % 2 == 0;
        var color = dark ? colors.DarkTriangle : colors.LightTriangle;
        var apexY = top ? column.Bottom : column.Top;
        var baseY = top ? column.Top : column.Bottom;

        using var path = new SKPath();
        path.MoveTo(column.Left, baseY);
        path.LineTo(column.Right, baseY);
        path.LineTo(column.MidX, apexY);
        path.Close();
        using (var fill = new SKPaint
        {
            IsAntialias = true,
            Shader = SKShader.CreateLinearGradient(
                new SKPoint(column.MidX, baseY),
                new SKPoint(column.MidX, apexY),
                new[] { Mix(color, SKColors.White, PointBaseLighten), Mix(color, SKColors.Black, PointApexDarken) },
                SKShaderTileMode.Clamp),
        })
        {
            canvas.DrawPath(path, fill);
        }

        using var edge = new SKPaint
        {
            Color = colors.PointEdge,
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = PointEdgeWidth,
        };
        canvas.DrawPath(path, edge);
    }

    private static void DrawDragged(SKCanvas canvas, BoardLayout layout, BoardPalette colors, DragPreview preview)
    {
        // Спека 21, §3: поднятая шашка чуть крупнее и с тем же подъёмом, что в верхней точке полёта.
        var radius = layout.CheckerRadius * (1f + DraggedGrowth);
        DrawChecker(canvas, colors, preview.X, preview.Y, radius, preview.IsWhite ? colors.WhiteChecker : colors.BlackChecker, FlightLift);
    }

    private static void DrawFlight(SKCanvas canvas, BoardLayout layout, BoardPalette colors, CheckerFlight flight)
    {
        var start = EndpointCenter(layout, flight.From);
        var end = EndpointCenter(layout, flight.To);
        // Спека 16, §2: путь с разгоном и торможением, шашка поднимается по дуге (тень отходит, шашка чуть крупнее).
        var progress = MotionPacing.Ease(flight.Progress);
        var arc = MotionPacing.Arc(flight.Progress);
        var x = start.X + ((end.X - start.X) * progress);
        var y = start.Y + ((end.Y - start.Y) * progress);
        var radius = layout.CheckerRadius * (1f + (FlightGrowth * arc));
        var lift = RaisedLift + ((FlightLift - RaisedLift) * arc);
        DrawChecker(canvas, colors, x, y, radius, flight.IsWhite ? colors.WhiteChecker : colors.BlackChecker, lift);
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

    private static void DrawPoint(SKCanvas canvas, BoardLayout layout, BoardSnapshot snapshot, BoardPalette colors, int number)
    {
        var column = layout.PointColumn(number);
        var top = BoardLayout.IsTopRow(number);
        var lastMove = snapshot.LastMovePoints.Contains(number);

        if (lastMove)
        {
            using var tint = new SKPaint { Color = colors.LastMove.WithAlpha(LastMoveAlpha), IsAntialias = true };
            canvas.DrawRect(column, tint);
        }

        if (snapshot.TargetPoints.Contains(number))
        {
            DrawTarget(canvas, column, colors);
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

        var white = snapshot.WhiteCheckers[number - 1];
        var black = snapshot.BlackCheckers[number - 1];
        var count = Math.Max(white, black);
        if (count > 0)
        {
            var isWhite = white > 0;
            var edge = top ? column.Top : column.Bottom;
            var movable = snapshot.MovablePoints.Contains(number);
            DrawStack(canvas, layout, colors, column.MidX, edge, top ? 1 : -1, count, isWhite, snapshot.SelectedPoint == number, movable);
        }

        // Маркер после стопки: его видно, пока стопка не дошла до острия пункта.
        if (lastMove)
        {
            var offset = LastMoveMarkerOffset(layout);
            DrawMarker(canvas, colors, column.MidX, top ? column.Top + offset : column.Bottom - offset, layout.ColumnWidth * LastMoveMarkerRadius);
        }
    }

    /// <summary>Уровни изгиба стрелок: стрелки одного ряда получают по очереди 0, 1, 2… — так они не сливаются (спека 20).</summary>
    /// <param name="arrows">Стрелки.</param>
    /// <returns>Уровень изгиба для каждой стрелки.</returns>
    public static IReadOnlyList<int> ArrowBends(IReadOnlyList<HintArrow> arrows)
    {
        ArgumentNullException.ThrowIfNull(arrows);
        var seen = new Dictionary<int, int>();
        var bends = new int[arrows.Count];
        for (var index = 0; index < arrows.Count; index++)
        {
            var key = RowKey(arrows[index]);
            seen.TryGetValue(key, out var count);
            bends[index] = count;
            seen[key] = count + 1;
        }

        return bends;
    }

    private static int RowKey(HintArrow arrow)
    {
        const int Bar = 1;
        const int Top = 2;
        const int Bottom = 3;
        const int Base = 4;
        static int Side(int number) => number <= 0 ? Bar : BoardLayout.IsTopRow(number) ? Top : Bottom;
        return (Side(arrow.FromNumber) * Base) + Side(arrow.ToNumber);
    }

    /// <summary>
    /// Стрелки хода: квадратичная кривая от пункта к пункту с наконечником по касательной (спеки 18 и 20).
    /// Стрелки одного ряда выгибаются к середине доски на разную высоту.
    /// </summary>
    private static void DrawArrows(SKCanvas canvas, BoardLayout layout, IReadOnlyList<HintArrow> arrows, SKColor color, byte alpha)
    {
        if (arrows.Count == 0)
        {
            return;
        }

        var head = layout.ColumnWidth * HintHeadShare;
        var halfHead = head * HintHeadWidthShare;
        using var line = new SKPaint
        {
            Color = color.WithAlpha(alpha),
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = layout.ColumnWidth * HintStrokeShare,
            StrokeCap = SKStrokeCap.Round,
        };
        using var tip = new SKPaint { Color = color.WithAlpha(alpha), IsAntialias = true };
        var bends = ArrowBends(arrows);
        var centerY = (layout.Top + layout.Bottom) / 2;
        for (var index = 0; index < arrows.Count; index++)
        {
            var from = HintAnchor(layout, arrows[index].FromNumber);
            var to = HintAnchor(layout, arrows[index].ToNumber);
            var dx = to.X - from.X;
            var dy = to.Y - from.Y;
            var length = MathF.Sqrt((dx * dx) + (dy * dy));
            if (length <= head)
            {
                continue;
            }

            var midX = (from.X + to.X) / 2;
            var midY = (from.Y + to.Y) / 2;
            var bulge = bends[index] * layout.ColumnWidth * BendShare;
            var control = new SKPoint(midX, midY + (midY < centerY ? bulge : -bulge));
            var tx = to.X - control.X;
            var ty = to.Y - control.Y;
            var tangent = MathF.Sqrt((tx * tx) + (ty * ty));
            if (tangent <= 0)
            {
                continue;
            }

            var ux = tx / tangent;
            var uy = ty / tangent;
            var baseX = to.X - (ux * head);
            var baseY = to.Y - (uy * head);
            using (var curve = new SKPath())
            {
                curve.MoveTo(from);
                curve.QuadTo(control, new SKPoint(baseX, baseY));
                canvas.DrawPath(curve, line);
            }

            using var path = new SKPath();
            path.MoveTo(to);
            path.LineTo(baseX - (uy * halfHead), baseY + (ux * halfHead));
            path.LineTo(baseX + (uy * halfHead), baseY - (ux * halfHead));
            path.Close();
            canvas.DrawPath(path, tip);
        }
    }

    private static SKPoint HintAnchor(BoardLayout layout, int number)
    {
        if (number == HintArrow.Bar)
        {
            return new SKPoint(layout.BarRect.MidX, layout.BarRect.MidY);
        }

        if (number == HintArrow.Home)
        {
            return new SKPoint(layout.HomeRect.MidX, layout.HomeRect.MidY);
        }

        var column = layout.PointColumn(number);
        var offset = layout.TriangleHeight * HintAnchorShare;
        return new SKPoint(column.MidX, BoardLayout.IsTopRow(number) ? column.Top + offset : column.Bottom - offset);
    }

    /// <summary>Цель хода: лёгкая заливка и сплошной контур — отличается от последнего хода формой, а не только цветом.</summary>
    private static void DrawTarget(SKCanvas canvas, SKRect area, BoardPalette colors)
    {
        using (var tint = new SKPaint { Color = colors.Target.WithAlpha(TargetAlpha), IsAntialias = true })
        {
            canvas.DrawRect(area, tint);
        }

        var contour = area;
        contour.Inflate(-HighlightStrokeWidth / HalfDivisor, -HighlightStrokeWidth / HalfDivisor);
        using var stroke = new SKPaint
        {
            Color = colors.Target,
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = HighlightStrokeWidth,
        };
        canvas.DrawRoundRect(contour, TargetCorner, TargetCorner, stroke);
    }

    private static void DrawMarker(SKCanvas canvas, BoardPalette colors, float x, float y, float radius)
    {
        using (var fill = new SKPaint { Color = colors.LastMove, IsAntialias = true })
        {
            canvas.DrawCircle(x, y, radius, fill);
        }

        using var ring = new SKPaint
        {
            Color = colors.CheckerOutline,
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = MarkerRingWidth,
        };
        canvas.DrawCircle(x, y, radius, ring);
    }

    private static void DrawPointLabel(SKCanvas canvas, BoardLayout layout, BoardPalette colors, SKRect column, bool top, int number)
    {
        using var paint = new SKPaint
        {
            Color = colors.FrameLabel,
            IsAntialias = true,
            TextSize = layout.LabelStrip * LabelTextRatio,
            TextAlign = SKTextAlign.Center,
        };
        var y = top
            ? column.Top - (layout.LabelStrip * (1 - LabelTextBaselineRatio))
            : column.Bottom + (layout.LabelStrip * LabelTextBaselineRatio);
        canvas.DrawText(number.ToString(CultureInfo.InvariantCulture), column.MidX, y, paint);
    }

    /// <summary>
    /// Рисует стопку; при числе шашек больше пяти сверху пишется число. Выбранная стопка: верхняя шашка приподнята и обведена кольцом.
    /// Стопка, которой можно ходить, — тонкое кольцо цвета целей на верхней шашке (спека 17, §3.3).
    /// </summary>
    private static void DrawStack(
        SKCanvas canvas,
        BoardLayout layout,
        BoardPalette colors,
        float centerX,
        float edgeY,
        int direction,
        int count,
        bool isWhite,
        bool ringOnTop,
        bool movableOnTop = false)
    {
        var radius = layout.CheckerRadius;
        var visible = Math.Min(count, BoardLayout.MaxVisibleStack);
        var color = isWhite ? colors.WhiteChecker : colors.BlackChecker;
        float centerY = 0;
        for (var i = 0; i < visible; i++)
        {
            centerY = edgeY + (direction * (radius + (i * 2 * radius)));
            var lift = ringOnTop && i == visible - 1 ? RaisedLift : 0f;
            DrawChecker(canvas, colors, centerX, centerY, radius, color, lift);
        }

        if (ringOnTop)
        {
            centerY -= radius * RaisedLift;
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
        else if (movableOnTop)
        {
            using var ring = new SKPaint
            {
                Color = colors.Target,
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = MovableRingStrokeWidth,
            };
            canvas.DrawCircle(centerX, centerY, radius + RingGap, ring);
        }
    }

    /// <summary>
    /// Объёмная шашка: мягкая тень на доске (радиальный градиент вместо размытия — дёшево на телефоне),
    /// тёмный бок, видимый снизу, верх с бликом сверху-слева, канавка у края и контур.
    /// </summary>
    /// <param name="canvas">Холст.</param>
    /// <param name="colors">Палитра.</param>
    /// <param name="x">Центр шашки по горизонтали (на доске).</param>
    /// <param name="y">Центр шашки по вертикали (на доске).</param>
    /// <param name="radius">Радиус.</param>
    /// <param name="color">Цвет верха шашки.</param>
    /// <param name="lift">Подъём над доской в долях радиуса: выбранная и летящая шашки «парят», тень уходит дальше.</param>
    private static void DrawChecker(SKCanvas canvas, BoardPalette colors, float x, float y, float radius, SKColor color, float lift = 0f)
    {
        var rise = radius * lift;
        var shadowX = x + (radius * CheckerShadowShiftX) + (rise / HalfDivisor);
        var shadowY = y + (radius * CheckerShadowShiftY) + rise;
        var shadowRadius = radius * CheckerShadowSpread;
        using (var shadow = new SKPaint
        {
            IsAntialias = true,
            Shader = SKShader.CreateRadialGradient(
                new SKPoint(shadowX, shadowY),
                shadowRadius,
                new[] { colors.CheckerShadow, colors.CheckerShadow, colors.CheckerShadow.WithAlpha(0) },
                new[] { 0f, CheckerShadowCore, 1f },
                SKShaderTileMode.Clamp),
        })
        {
            canvas.DrawCircle(shadowX, shadowY, shadowRadius, shadow);
        }

        var top = y - rise;
        using (var side = new SKPaint { Color = Mix(color, SKColors.Black, CheckerEdgeDarken), IsAntialias = true })
        {
            canvas.DrawCircle(x, top + (radius * CheckerEdgeDepth), radius, side);
        }

        using (var face = new SKPaint
        {
            IsAntialias = true,
            Shader = SKShader.CreateRadialGradient(
                new SKPoint(x + (radius * CheckerHighlightX), top + (radius * CheckerHighlightY)),
                radius * CheckerHighlightRadius,
                new[] { Mix(color, SKColors.White, CheckerHighlightLighten), color, Mix(color, SKColors.Black, CheckerRimDarken) },
                new[] { 0f, CheckerMiddleStop, 1f },
                SKShaderTileMode.Clamp),
        })
        {
            canvas.DrawCircle(x, top, radius, face);
        }

        using (var groove = new SKPaint
        {
            Color = Mix(color, SKColors.Black, CheckerGrooveDarken).WithAlpha(CheckerGrooveAlpha),
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = Math.Max(1f, radius * CheckerGrooveWidth),
        })
        {
            canvas.DrawCircle(x, top, radius * CheckerGrooveRatio, groove);
        }

        using var outline = new SKPaint
        {
            Color = colors.CheckerOutline.WithAlpha(CheckerOutlineAlpha),
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = CheckerOutlineWidth,
        };
        canvas.DrawCircle(x, top, radius, outline);
    }

    private static void DrawBar(SKCanvas canvas, BoardLayout layout, BoardSnapshot snapshot, BoardPalette colors)
    {
        var bar = layout.BarRect;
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
            DrawStack(canvas, layout, colors, bar.MidX, middle, 1, snapshot.WhiteBar, true, snapshot.BarSelected && snapshot.HumanIsWhite, snapshot.BarMovable && snapshot.HumanIsWhite);
        }

        if (snapshot.BlackBar > 0)
        {
            DrawStack(canvas, layout, colors, bar.MidX, middle, -1, snapshot.BlackBar, false, snapshot.BarSelected && !snapshot.HumanIsWhite, snapshot.BarMovable && !snapshot.HumanIsWhite);
        }
    }

    private static void DrawHome(SKCanvas canvas, BoardLayout layout, BoardSnapshot snapshot, BoardPalette colors)
    {
        var home = layout.HomeRect;
        if (snapshot.HomeIsTarget)
        {
            DrawTarget(canvas, home, colors);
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
            Color = colors.FrameLabel,
            IsAntialias = true,
            TextSize = layout.ColumnWidth * TrayCountRatio,
            TextAlign = SKTextAlign.Center,
        };
        canvas.DrawText(count.ToString(CultureInfo.InvariantCulture), x, baseline, paint);
    }

    /// <summary>Шашки в лотке видны с ребра: плашки с вертикальным градиентом — сверху светлее, снизу темнее.</summary>
    private static void DrawHomeStack(SKCanvas canvas, BoardPalette colors, SKRect area, int count, SKColor color, bool fromBottom)
    {
        var slot = (area.Height - (2 * HomeInset)) / Board.CheckersPerPlayer;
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
            using var fill = new SKPaint
            {
                IsAntialias = true,
                Shader = SKShader.CreateLinearGradient(
                    new SKPoint(rect.Left, rect.Top),
                    new SKPoint(rect.Left, rect.Bottom),
                    new[] { Mix(color, SKColors.White, CheckerHighlightLighten), Mix(color, SKColors.Black, CheckerEdgeDarken) },
                    SKShaderTileMode.Clamp),
            };
            canvas.DrawRect(rect, fill);
            canvas.DrawRect(rect, outline);
        }
    }

    private static void DrawDice(SKCanvas canvas, BoardLayout layout, BoardSnapshot snapshot, BoardPalette colors, DiceThrowState? diceThrow)
    {
        var count = snapshot.Dice.Count;
        for (var i = 0; i < count; i++)
        {
            var die = snapshot.Dice[i];
            var frame = diceThrow is { } current
                ? DiceRollAnimation.Frame(i, count, current.Side, current.ElapsedMs, die.Value)
                : DieFrame.Rest(die.Value);
            DrawDie(canvas, layout.DieRect(i, count), colors, frame, die.Used);
        }
    }

    /// <summary>
    /// Объёмный кубик: верхняя грань с пипсами, под ней корпус со сдвигом вниз-вправо (видны две боковые грани),
    /// блик и мягкая тень. В покое верхняя грань ровно совпадает с местом кубика — на этом стоят пиксельные тесты.
    /// </summary>
    private static void DrawDie(SKCanvas canvas, SKRect rest, BoardPalette colors, DieFrame frame, bool used)
    {
        var size = rest.Width;
        var corner = size * DieCornerRatio;
        var ground = rest;
        ground.Offset(frame.OffsetX * size, frame.OffsetY * size);
        var depth = size * (DieDepthRatio + (frame.Tumble * DieTumbleDepth));
        var lift = frame.Lift * size * DieLiftScale;

        // Использованный кубик гасится целиком слоем: иначе полупрозрачный верх просвечивал бы корпус.
        var layered = used;
        if (layered)
        {
            using var layer = new SKPaint { Color = SKColors.White.WithAlpha(UsedDieAlpha) };
            canvas.SaveLayer(layer);
        }

        var fade = Math.Clamp(1f - (frame.Lift * DieShadowLiftFade), 0f, 1f);
        var shadowRect = new SKRect(ground.Left + depth, ground.Top + depth, ground.Right + depth, ground.Bottom + depth);
        shadowRect.Inflate(frame.Lift * size * DieShadowLiftFade / HalfDivisor, frame.Lift * size * DieShadowLiftFade / HalfDivisor);
        using (var shadow = new SKPaint
        {
            Color = colors.DieShadow.WithAlpha((byte)(colors.DieShadow.Alpha * fade)),
            IsAntialias = true,
            MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, size * DieShadowBlurRatio),
        })
        {
            canvas.DrawRoundRect(shadowRect, corner, corner, shadow);
        }

        var top = ground;
        top.Offset(0f, -lift);
        canvas.Save();
        canvas.RotateDegrees(frame.RotationDeg, top.MidX, top.MidY);

        var body = new SKRect(top.Left, top.Top, top.Right + (depth * DieSideShiftRatio), top.Bottom + depth);
        using (var bodyPaint = new SKPaint
        {
            IsAntialias = true,
            Shader = SKShader.CreateLinearGradient(
                new SKPoint(body.Left, body.Top),
                new SKPoint(body.Right, body.Bottom),
                new[] { colors.DieSide, colors.DieShade },
                SKShaderTileMode.Clamp),
        })
        {
            canvas.DrawRoundRect(body, corner, corner, bodyPaint);
        }

        using (var face = new SKPaint
        {
            IsAntialias = true,
            Shader = SKShader.CreateLinearGradient(
                new SKPoint(top.Left, top.Top),
                new SKPoint(top.Right, top.Bottom),
                new[] { colors.DieFace, Mix(colors.DieFace, colors.DieShade, DieFaceShadeMix) },
                SKShaderTileMode.Clamp),
        })
        {
            canvas.DrawRoundRect(top, corner, corner, face);
        }

        using (var gloss = new SKPaint
        {
            IsAntialias = true,
            Shader = SKShader.CreateLinearGradient(
                new SKPoint(top.Left, top.Top),
                new SKPoint(top.Left, top.Top + (top.Height * DieGlossHeight)),
                new[] { SKColors.White.WithAlpha(DieGlossAlpha), SKColors.White.WithAlpha(0) },
                SKShaderTileMode.Clamp),
        })
        {
            canvas.DrawRoundRect(top, corner, corner, gloss);
        }

        using (var outline = new SKPaint
        {
            Color = colors.DieOutline,
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = StrokeWidth,
        })
        {
            canvas.DrawRoundRect(top, corner, corner, outline);
        }

        using (var pip = new SKPaint { Color = colors.DiePip, IsAntialias = true })
        {
            var pipRadius = size * PipRadiusRatio;
            foreach (var (x, y) in DiePips.Positions(frame.Face))
            {
                canvas.DrawCircle(top.Left + (top.Width * x), top.Top + (top.Height * y), pipRadius, pip);
            }
        }

        canvas.Restore();
        if (layered)
        {
            canvas.Restore();
        }
    }

    private static SKColor Mix(SKColor from, SKColor to, float amount) => new(
        (byte)(from.Red + ((to.Red - from.Red) * amount)),
        (byte)(from.Green + ((to.Green - from.Green) * amount)),
        (byte)(from.Blue + ((to.Blue - from.Blue) * amount)),
        from.Alpha);
}
