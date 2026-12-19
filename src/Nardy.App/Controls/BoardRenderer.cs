using SkiaSharp;
using Nardy.App.ViewModels;

namespace Nardy.App.Controls;

/// <summary>Рисует снимок доски в PNG без окна. Тот же <see cref="BoardPainter"/>, что и в окне; используется режимом --render и тестами.</summary>
public static class BoardRenderer
{
    private const int PngQuality = 100;

    /// <summary>Рисует доску в PNG.</summary>
    /// <param name="snapshot">Что рисовать.</param>
    /// <param name="width">Ширина, пикселей.</param>
    /// <param name="height">Высота, пикселей.</param>
    /// <param name="dark">Тёмная палитра.</param>
    /// <returns>Байты PNG или отказ с причиной.</returns>
    public static Result<byte[]> RenderPng(BoardSnapshot snapshot, int width, int height, bool dark)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);

        using var surface = SKSurface.Create(new SKImageInfo(width, height));
        if (surface is null)
        {
            return Result<byte[]>.Fail("Не удалось создать поверхность рисования.");
        }

        BoardPainter.Paint(surface.Canvas, width, height, snapshot, BoardPalette.For(dark, snapshot.Style));
        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Png, PngQuality);
        return data is null
            ? Result<byte[]>.Fail("Не удалось закодировать PNG.")
            : Result<byte[]>.Ok(data.ToArray());
    }
}
