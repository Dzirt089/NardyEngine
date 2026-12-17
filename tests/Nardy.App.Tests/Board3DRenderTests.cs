using Nardy.App.Controls;
using Nardy.App.ViewModels;
using SkiaSharp;

namespace Nardy.App.Tests;

/// <summary>Объёмная доска (спека 15, §5): кэш статики, рама, свет, шашки, подсветки формой.</summary>
public sealed class Board3DRenderTests
{
    private const int Width = 1100;
    private const int Height = 660;
    private const float UnitScale = 1f;
    private const float PhoneScale = 2.75f;
    private const float QuarterRadius = 0.45f;
    private const int ShadowGap = 3;
    private const int StrongChannel = 180;
    private const int WeakChannel = 120;
    private const int OtherWidth = 900;

    private static SKBitmap Draw(BoardSnapshot snapshot, bool dark = false)
    {
        var png = BoardRenderer.RenderPng(snapshot, Width, Height, dark);
        Assert.True(png.IsSuccess);
        return SKBitmap.Decode(png.Value);
    }

    private static float Brightness(SKColor color) => color.Red + color.Green + color.Blue;

    private static BoardSnapshot WithWhiteOnPointOne()
    {
        var white = new int[Point.Count];
        white[0] = 1;
        return BoardSnapshot.Empty with { WhiteCheckers = white };
    }

    private static SKPoint BottomCheckerCenter(BoardLayout layout, int point)
    {
        var column = layout.PointColumn(point);
        return new SKPoint(column.MidX, column.Bottom - layout.CheckerRadius);
    }

    [Fact]
    public void Статический_слой_кэшируется_для_того_же_размера_и_темы()
    {
        using var layer = new BoardStaticLayer();
        var first = layer.Get(Width, Height, UnitScale, BoardPalette.Light);

        Assert.Same(first, layer.Get(Width, Height, UnitScale, BoardPalette.Light));
    }

    [Fact]
    public void Другой_размер_даёт_новый_статический_слой()
    {
        using var layer = new BoardStaticLayer();
        var first = layer.Get(Width, Height, UnitScale, BoardPalette.Light);

        Assert.NotSame(first, layer.Get(OtherWidth, Height, UnitScale, BoardPalette.Light));
    }

    [Fact]
    public void Другая_тема_даёт_новый_статический_слой()
    {
        using var layer = new BoardStaticLayer();
        var first = layer.Get(Width, Height, UnitScale, BoardPalette.Light);

        Assert.NotSame(first, layer.Get(Width, Height, UnitScale, BoardPalette.Dark));
    }

    [Fact]
    public void Статический_слой_рисуется_в_пикселях_экрана()
    {
        using var layer = new BoardStaticLayer();
        var image = layer.Get(Width, Height, PhoneScale, BoardPalette.Light);

        Assert.Equal((int)MathF.Ceiling(Width * PhoneScale), image.Width);
    }

    [Fact]
    public void Рама_доски_отличается_от_фона_стола()
    {
        using var bitmap = Draw(BoardSnapshot.Empty);
        var layout = new BoardLayout(Width, Height);
        var bar = layout.BarRect;

        Assert.NotEqual(BoardPalette.Light.Background, bitmap.GetPixel((int)bar.MidX, (int)(layout.Margin + (layout.LabelStrip / 2))));
    }

    [Fact]
    public void Сукно_освещено_сверху_слева()
    {
        using var bitmap = Draw(BoardSnapshot.Empty);
        var layout = new BoardLayout(Width, Height);
        var middle = (int)(layout.Top + (layout.BoardHeight / 2));
        var left = bitmap.GetPixel((int)(layout.Margin + (layout.ColumnWidth / 2)), middle);
        var right = bitmap.GetPixel((int)(layout.HomeRect.Left - (layout.ColumnWidth / 2)), middle);

        Assert.True(Brightness(left) > Brightness(right));
    }

    [Fact]
    public void Шашка_объёмная_верх_светлее_низа()
    {
        using var bitmap = Draw(WithWhiteOnPointOne());
        var layout = new BoardLayout(Width, Height);
        var center = BottomCheckerCenter(layout, 1);
        var offset = layout.CheckerRadius * QuarterRadius;
        var upper = bitmap.GetPixel((int)(center.X - offset), (int)(center.Y - offset));
        var lower = bitmap.GetPixel((int)(center.X + offset), (int)(center.Y + offset));

        Assert.True(Brightness(upper) > Brightness(lower));
    }

    [Fact]
    public void Шашка_отбрасывает_тень_на_доску()
    {
        var layout = new BoardLayout(Width, Height);
        var center = BottomCheckerCenter(layout, 2);
        var white = new int[Point.Count];
        white[1] = 1;
        using var empty = Draw(BoardSnapshot.Empty);
        using var withChecker = Draw(BoardSnapshot.Empty with { WhiteCheckers = white });
        var x = (int)(center.X + layout.CheckerRadius + ShadowGap);
        var y = (int)center.Y;

        Assert.True(Brightness(withChecker.GetPixel(x, y)) < Brightness(empty.GetPixel(x, y)));
    }

    [Fact]
    public void Цель_обведена_контуром_а_не_только_залита()
    {
        var column = new BoardLayout(Width, Height).PointColumn(13);
        using var bitmap = Draw(BoardSnapshot.Empty with { TargetPoints = new[] { 13 } });
        var edge = bitmap.GetPixel((int)column.Left + 1, (int)column.MidY);

        Assert.True(edge.Green > StrongChannel && edge.Red < WeakChannel);
    }

    [Fact]
    public void Последний_ход_отмечен_маркером_у_основания_пункта()
    {
        var layout = new BoardLayout(Width, Height);
        var column = layout.PointColumn(13);
        using var bitmap = Draw(BoardSnapshot.Empty with { LastMovePoints = new[] { 13 } });
        var marker = bitmap.GetPixel((int)column.MidX, (int)(column.Top + BoardPainter.LastMoveMarkerOffset(layout)));

        Assert.True(marker.Blue > StrongChannel && marker.Red < WeakChannel);
    }
}
