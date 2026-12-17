using Nardy.App.Controls;
using SkiaSharp;

namespace Nardy.App.Tests;

/// <summary>Токены состояний интерфейса (спека 15, §6): карточки, наведение, нажатие — только из палитры.</summary>
public sealed class UiStateTokensTests
{
    private const double TextContrast = 4.5;
    private const double Linear = 0.03928;
    private const double LinearDivisor = 12.92;
    private const double GammaOffset = 0.055;
    private const double GammaDivisor = 1.055;
    private const double Gamma = 2.4;
    private const double RedWeight = 0.2126;
    private const double GreenWeight = 0.7152;
    private const double BlueWeight = 0.0722;
    private const double Flare = 0.05;
    private const double ChannelMax = 255.0;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Кисть_карточки_берётся_из_палитры(bool dark)
    {
        var palette = BoardPalette.For(dark);

        Assert.Equal(ThemeBrushes.ToColor(palette.CardBackground), ThemeBrushes.BrushColors(palette)[ThemeBrushes.CardBackgroundKey]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Кисть_наведения_берётся_из_палитры(bool dark)
    {
        var palette = BoardPalette.For(dark);

        Assert.Equal(ThemeBrushes.ToColor(palette.ControlHover), ThemeBrushes.BrushColors(palette)[ThemeBrushes.ControlHoverKey]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Кисть_нажатия_берётся_из_палитры(bool dark)
    {
        var palette = BoardPalette.For(dark);

        Assert.Equal(ThemeBrushes.ToColor(palette.ControlPressed), ThemeBrushes.BrushColors(palette)[ThemeBrushes.ControlPressedKey]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Кисть_наведения_на_акцент_берётся_из_палитры(bool dark)
    {
        var palette = BoardPalette.For(dark);

        Assert.Equal(ThemeBrushes.ToColor(palette.AccentHover), ThemeBrushes.BrushColors(palette)[ThemeBrushes.AccentHoverKey]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Наведение_отличается_от_фона_кнопки(bool dark)
    {
        var palette = BoardPalette.For(dark);

        Assert.NotEqual(palette.PanelBackground, palette.ControlHover);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Нажатие_отличается_от_наведения(bool dark)
    {
        var palette = BoardPalette.For(dark);

        Assert.NotEqual(palette.ControlHover, palette.ControlPressed);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Основной_текст_контрастен_карточке(bool dark)
    {
        var palette = BoardPalette.For(dark);

        Assert.True(Contrast(palette.PrimaryText, palette.CardBackground) >= TextContrast);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Второстепенный_текст_контрастен_карточке(bool dark)
    {
        var palette = BoardPalette.For(dark);

        Assert.True(Contrast(palette.MutedText, palette.CardBackground) >= TextContrast);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Основной_текст_контрастен_нажатой_кнопке(bool dark)
    {
        var palette = BoardPalette.For(dark);

        Assert.True(Contrast(palette.PrimaryText, palette.ControlPressed) >= TextContrast);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Текст_на_акценте_контрастен_акценту_при_наведении(bool dark)
    {
        var palette = BoardPalette.For(dark);

        Assert.True(Contrast(palette.AccentText, palette.AccentHover) >= TextContrast);
    }

    private static double Contrast(SKColor a, SKColor b)
    {
        var la = Luminance(a);
        var lb = Luminance(b);
        return (Math.Max(la, lb) + Flare) / (Math.Min(la, lb) + Flare);
    }

    private static double Luminance(SKColor c) =>
        (RedWeight * Channel(c.Red)) + (GreenWeight * Channel(c.Green)) + (BlueWeight * Channel(c.Blue));

    private static double Channel(byte value)
    {
        var s = value / ChannelMax;
        return s <= Linear ? s / LinearDivisor : Math.Pow((s + GammaOffset) / GammaDivisor, Gamma);
    }
}
