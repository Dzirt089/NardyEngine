using Nardy.App.Controls;
using Nardy.App.ViewModels;
using SkiaSharp;

namespace Nardy.App.Tests;

public sealed class ThemeTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Фон_доски_совпадает_с_фоном_окна(bool dark)
    {
        var palette = BoardPalette.For(dark);

        Assert.Equal(palette.WindowBackground, palette.Background);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Основной_текст_контрастен_фону_окна_и_панели(bool dark)
    {
        var palette = BoardPalette.For(dark);

        Assert.True(Contrast(palette.PrimaryText, palette.WindowBackground) >= 4.5);
        Assert.True(Contrast(palette.PrimaryText, palette.PanelBackground) >= 4.5);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Второстепенный_текст_контрастен_панели_и_окну(bool dark)
    {
        var palette = BoardPalette.For(dark);

        Assert.True(Contrast(palette.MutedText, palette.PanelBackground) >= 4.5);
        Assert.True(Contrast(palette.MutedText, palette.WindowBackground) >= 4.5);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Текст_на_акценте_контрастен_акценту(bool dark)
    {
        var palette = BoardPalette.For(dark);

        Assert.True(Contrast(palette.AccentText, palette.Accent) >= 4.5);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Акцент_заметен_на_панели_и_окне(bool dark)
    {
        var palette = BoardPalette.For(dark);

        Assert.True(Contrast(palette.Accent, palette.PanelBackground) >= 3.0);
        Assert.True(Contrast(palette.Accent, palette.WindowBackground) >= 3.0);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Кисти_интерфейса_берут_цвета_из_палитры(bool dark)
    {
        var palette = BoardPalette.For(dark);

        var colors = ThemeBrushes.BrushColors(palette);

        Assert.Equal(ThemeBrushes.ToColor(palette.WindowBackground), colors[ThemeBrushes.WindowBackgroundKey]);
        Assert.Equal(ThemeBrushes.ToColor(palette.PanelBackground), colors[ThemeBrushes.PanelBackgroundKey]);
        Assert.Equal(ThemeBrushes.ToColor(palette.PanelBorder), colors[ThemeBrushes.PanelBorderKey]);
        Assert.Equal(ThemeBrushes.ToColor(palette.PrimaryText), colors[ThemeBrushes.PrimaryTextKey]);
        Assert.Equal(ThemeBrushes.ToColor(palette.MutedText), colors[ThemeBrushes.MutedTextKey]);
        Assert.Equal(ThemeBrushes.ToColor(palette.Accent), colors[ThemeBrushes.AccentKey]);
        Assert.Equal(ThemeBrushes.ToColor(palette.AccentText), colors[ThemeBrushes.AccentTextKey]);
    }

    [Fact]
    public void Отрисовка_доски_не_заливает_область_вне_своей_области()
    {
        var outside = new SKColor(0xFF, 0x00, 0xFF);
        using var bitmap = new SKBitmap(400, 300);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(outside);
        canvas.Save();
        canvas.ClipRect(new SKRect(0, 0, 200, 300));
        BoardPainter.Paint(canvas, 200, 300, BoardSnapshot.Empty, BoardPalette.Light);
        canvas.Restore();
        canvas.Flush();

        Assert.Equal(outside, bitmap.GetPixel(350, 150));
    }

    private static double Contrast(SKColor first, SKColor second)
    {
        var lighter = Math.Max(Luminance(first), Luminance(second));
        var darker = Math.Min(Luminance(first), Luminance(second));
        return (lighter + 0.05) / (darker + 0.05);
    }

    private static double Luminance(SKColor color) =>
        (0.2126 * Channel(color.Red)) + (0.7152 * Channel(color.Green)) + (0.0722 * Channel(color.Blue));

    private static double Channel(byte value)
    {
        var normalized = value / 255.0;
        return normalized <= 0.03928 ? normalized / 12.92 : Math.Pow((normalized + 0.055) / 1.055, 2.4);
    }
}
