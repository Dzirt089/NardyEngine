using SkiaSharp;

namespace Nardy.App.Controls;

/// <summary>
/// Кэш статического слоя доски: стол, деревянная рама, сукно, пункты, бар, лоток и номера пунктов не зависят от позиции,
/// поэтому рисуются один раз в растровый <see cref="SKImage"/> и дальше только копируются на холст (спека 15, §5).
/// Ключ — размер области, масштаб экрана и палитра. Хранит несколько последних слоёв, вытесненные освобождает.
/// </summary>
public sealed class BoardStaticLayer : IDisposable
{
    private const int Capacity = 4;

    private readonly object _gate = new();
    private readonly List<Entry> _entries = new();
    private bool _disposed;

    /// <summary>Общий кэш, которым пользуется <see cref="BoardPainter"/>.</summary>
    public static BoardStaticLayer Shared { get; } = new();

    /// <summary>Слой для области; при первом запросе с этим ключом рисует его.</summary>
    /// <param name="width">Ширина области в логических единицах.</param>
    /// <param name="height">Высота области в логических единицах.</param>
    /// <param name="scale">Масштаб экрана: сколько пикселей в логической единице.</param>
    /// <param name="palette">Палитра темы.</param>
    /// <returns>Растровый слой размером в пикселях экрана; владеет им кэш.</returns>
    public SKImage Get(float width, float height, float scale, BoardPalette palette) =>
        Get(width, height, scale, palette, showPointNumbers: true);

    /// <summary>Слой для области с учётом показа номеров пунктов (они тоже статика и кэшируются).</summary>
    /// <param name="width">Ширина области в логических единицах.</param>
    /// <param name="height">Высота области в логических единицах.</param>
    /// <param name="scale">Масштаб экрана.</param>
    /// <param name="palette">Палитра темы.</param>
    /// <param name="showPointNumbers">Рисовать номера пунктов.</param>
    /// <returns>Растровый слой; владеет им кэш.</returns>
    public SKImage Get(float width, float height, float scale, BoardPalette palette, bool showPointNumbers)
    {
        ArgumentNullException.ThrowIfNull(palette);
        lock (_gate)
        {
            return Find(width, height, scale, palette, showPointNumbers);
        }
    }

    /// <summary>Копирует слой на холст в прямоугольник (0, 0, width, height).</summary>
    /// <param name="canvas">Холст; масштаб экрана берётся из его матрицы.</param>
    /// <param name="width">Ширина области.</param>
    /// <param name="height">Высота области.</param>
    /// <param name="palette">Палитра темы.</param>
    public void Draw(SKCanvas canvas, float width, float height, BoardPalette palette) =>
        Draw(canvas, width, height, palette, showPointNumbers: true);

    /// <summary>Копирует слой с учётом показа номеров пунктов.</summary>
    /// <param name="canvas">Холст; масштаб экрана берётся из его матрицы.</param>
    /// <param name="width">Ширина области.</param>
    /// <param name="height">Высота области.</param>
    /// <param name="palette">Палитра темы.</param>
    /// <param name="showPointNumbers">Рисовать номера пунктов.</param>
    public void Draw(SKCanvas canvas, float width, float height, BoardPalette palette, bool showPointNumbers)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(palette);
        var scale = Math.Abs(canvas.TotalMatrix.ScaleX);
        if (scale <= 0f || float.IsNaN(scale))
        {
            scale = 1f;
        }

        // Рисование под тем же замком, что и вытеснение: слой не освободится, пока его копируют.
        lock (_gate)
        {
            var image = Find(width, height, scale, palette, showPointNumbers);
            using var paint = new SKPaint { FilterQuality = SKFilterQuality.Medium, IsAntialias = false };
            canvas.DrawImage(image, new SKRect(0, 0, image.Width / scale, image.Height / scale), paint);
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            foreach (var entry in _entries)
            {
                entry.Image.Dispose();
            }

            _entries.Clear();
        }
    }

    private SKImage Find(float width, float height, float scale, BoardPalette palette, bool showPointNumbers)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var pixelWidth = Math.Max(1, (int)MathF.Ceiling(width * scale));
        var pixelHeight = Math.Max(1, (int)MathF.Ceiling(height * scale));
        for (var i = 0; i < _entries.Count; i++)
        {
            var entry = _entries[i];
            if (entry.PixelWidth == pixelWidth && entry.PixelHeight == pixelHeight && entry.Scale == scale
                && entry.Palette == palette && entry.ShowPointNumbers == showPointNumbers)
            {
                // Последний использованный — в конец списка: вытесняется самый давний.
                _entries.RemoveAt(i);
                _entries.Add(entry);
                return entry.Image;
            }
        }

        var image = Render(width, height, scale, pixelWidth, pixelHeight, palette, showPointNumbers);
        if (_entries.Count == Capacity)
        {
            _entries[0].Image.Dispose();
            _entries.RemoveAt(0);
        }

        _entries.Add(new Entry(pixelWidth, pixelHeight, scale, palette, showPointNumbers, image));
        return image;
    }

    private static SKImage Render(float width, float height, float scale, int pixelWidth, int pixelHeight, BoardPalette palette, bool showPointNumbers)
    {
        using var surface = SKSurface.Create(new SKImageInfo(pixelWidth, pixelHeight, SKColorType.Rgba8888, SKAlphaType.Premul));
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.Transparent);
        canvas.Scale(scale);
        BoardPainter.PaintStatic(canvas, new BoardLayout(width, height), palette, showPointNumbers);
        canvas.Flush();
        return surface.Snapshot();
    }

    private sealed record Entry(int PixelWidth, int PixelHeight, float Scale, BoardPalette Palette, bool ShowPointNumbers, SKImage Image);
}
