using Nardy.App.Controls;
using Nardy.App.ViewModels;
using SkiaSharp;

namespace Nardy.App.Tests;

public sealed class BoardRenderTests
{
    private const int Width = 1100;
    private const int Height = 660;
    private const int DarkPipLimit = 90;
    private const int LightFaceLimit = 200;

    private static BoardSnapshot WithDice(params int[] values) =>
        BoardSnapshot.Empty with { Dice = values.Select(value => new DieView(value, false)).ToList().AsReadOnly() };

    private static SKBitmap Decode(BoardSnapshot snapshot, bool dark = false)
    {
        var png = BoardRenderer.RenderPng(snapshot, Width, Height, dark);
        Assert.True(png.IsSuccess);
        return SKBitmap.Decode(png.Value);
    }

    private static SKColor PixelAt(SKBitmap bitmap, SKRect die, (float X, float Y) unit) =>
        bitmap.GetPixel((int)(die.Left + (die.Width * unit.X)), (int)(die.Top + (die.Height * unit.Y)));

    [Fact]
    public void Рендер_создаёт_непустой_PNG()
    {
        var png = BoardRenderer.RenderPng(WithDice(3, 5), Width, Height, dark: false);

        Assert.True(png.IsSuccess && png.Value.Length > 1000);
    }

    [Fact]
    public void Рендер_создаёт_PNG_заданного_размера()
    {
        using var bitmap = Decode(WithDice(3, 5));

        Assert.Equal((Width, Height), (bitmap.Width, bitmap.Height));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void Кубик_нарисован_точками_в_их_центрах(int value)
    {
        using var bitmap = Decode(WithDice(value));
        var die = new BoardLayout(Width, Height).DieRect(0, 1);

        var allDark = DiePips.Positions(value).All(pip => PixelAt(bitmap, die, pip).Red < DarkPipLimit);

        Assert.True(allDark);
    }

    [Fact]
    public void У_тройки_свободный_угол_грани_светлый()
    {
        using var bitmap = Decode(WithDice(3));
        var die = new BoardLayout(Width, Height).DieRect(0, 1);

        Assert.True(PixelAt(bitmap, die, (0.73f, 0.27f)).Red > LightFaceLimit);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(3, 3)]
    [InlineData(4, 4)]
    [InlineData(5, 5)]
    [InlineData(6, 6)]
    public void Число_точек_равно_значению_кубика(int value, int expected)
    {
        Assert.Equal(expected, DiePips.Positions(value).Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    public void Недопустимое_значение_кубика_отклоняется(int value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DiePips.Positions(value));
    }

    [Fact]
    public void Кубик_не_нарисован_цифрой_у_центра_нет_лишней_тёмной_области()
    {
        using var bitmap = Decode(WithDice(2));
        var die = new BoardLayout(Width, Height).DieRect(0, 1);

        // У двойки центр грани свободен; цифра «2» закрасила бы его.
        Assert.True(PixelAt(bitmap, die, (0.5f, 0.5f)).Red > LightFaceLimit);
    }

    [Fact]
    public void Тёмная_тема_даёт_другой_фон()
    {
        using var light = Decode(BoardSnapshot.Empty, dark: false);
        using var dark = Decode(BoardSnapshot.Empty, dark: true);

        Assert.NotEqual(light.GetPixel(1, 1), dark.GetPixel(1, 1));
    }

    [Fact]
    public void Кубик_читаем_в_тёмной_теме()
    {
        using var bitmap = Decode(WithDice(3), dark: true);
        var die = new BoardLayout(Width, Height).DieRect(0, 1);

        Assert.True(PixelAt(bitmap, die, (0.73f, 0.27f)).Red > LightFaceLimit && PixelAt(bitmap, die, (0.5f, 0.5f)).Red < DarkPipLimit);
    }

    [Fact]
    public void Подсветка_последнего_хода_меняет_цвет_пункта()
    {
        var column = new BoardLayout(Width, Height).PointColumn(13);
        using var plain = Decode(BoardSnapshot.Empty);
        using var marked = Decode(BoardSnapshot.Empty with { LastMovePoints = new[] { 13 } });

        var x = (int)column.MidX;
        var y = (int)(column.Top + (column.Height / 4));
        Assert.NotEqual(plain.GetPixel(x, y), marked.GetPixel(x, y));
    }

    [Fact]
    public void Подсветка_цели_меняет_цвет_пункта()
    {
        var column = new BoardLayout(Width, Height).PointColumn(13);
        using var plain = Decode(BoardSnapshot.Empty);
        using var marked = Decode(BoardSnapshot.Empty with { TargetPoints = new[] { 13 } });

        var x = (int)column.MidX;
        var y = (int)(column.Top + (column.Height / 4));
        Assert.NotEqual(plain.GetPixel(x, y), marked.GetPixel(x, y));
    }

    [Fact]
    public void Нулевая_ширина_отклоняется()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => BoardRenderer.RenderPng(BoardSnapshot.Empty, 0, Height, dark: false));
    }
}
