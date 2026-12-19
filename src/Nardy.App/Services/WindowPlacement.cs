namespace Nardy.App.Services;

/// <summary>Положение и размер окна Desktop между запусками (спека 21, §4).</summary>
/// <param name="Left">Левый край окна, пиксели экрана; <see cref="double.NaN"/> — центрировать.</param>
/// <param name="Top">Верхний край окна, пиксели экрана; <see cref="double.NaN"/> — центрировать.</param>
/// <param name="Width">Ширина окна, DIP.</param>
/// <param name="Height">Высота окна, DIP.</param>
/// <param name="Maximized">Окно было развёрнуто.</param>
public sealed record WindowPlacement(double Left, double Top, double Width, double Height, bool Maximized)
{
    /// <summary>Минимальная ширина окна, DIP (как MinWidth у MainWindow).</summary>
    public const double MinWidth = 860;

    /// <summary>Минимальная высота окна, DIP (как MinHeight у MainWindow).</summary>
    public const double MinHeight = 560;

    /// <summary>
    /// Подгоняет окно под рабочую область экрана: слишком мелкое поднимается до минимума, за пределами области —
    /// прижимается внутрь, без координат — центрируется. Флаг максимализации не меняется.
    /// </summary>
    /// <param name="areaLeft">Левый край рабочей области, пиксели экрана.</param>
    /// <param name="areaTop">Верхний край рабочей области, пиксели экрана.</param>
    /// <param name="areaWidthPx">Ширина рабочей области, пиксели экрана.</param>
    /// <param name="areaHeightPx">Высота рабочей области, пиксели экрана.</param>
    /// <param name="scaling">Масштаб экрана (DIP → пиксели).</param>
    /// <param name="minWidth">Минимальная ширина, DIP.</param>
    /// <param name="minHeight">Минимальная высота, DIP.</param>
    /// <returns>Подогнанное положение.</returns>
    public WindowPlacement Fit(
        double areaLeft,
        double areaTop,
        double areaWidthPx,
        double areaHeightPx,
        double scaling,
        double minWidth = MinWidth,
        double minHeight = MinHeight)
    {
        var scale = scaling > 0 ? scaling : 1;
        var width = FitSize(Width, minWidth, areaWidthPx, scale);
        var height = FitSize(Height, minHeight, areaHeightPx, scale);
        var left = FitCoordinate(Left, areaLeft, areaWidthPx, width * scale);
        var top = FitCoordinate(Top, areaTop, areaHeightPx, height * scale);
        return this with { Left = left, Top = top, Width = width, Height = height };
    }

    private static double FitSize(double value, double min, double areaPx, double scale)
    {
        var minPx = Math.Min(min * scale, areaPx);
        var px = double.IsNaN(value) || double.IsInfinity(value) ? minPx : value * scale;
        return Math.Clamp(px, minPx, areaPx) / scale;
    }

    private static double FitCoordinate(double value, double areaStart, double areaPx, double windowPx)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            return areaStart + ((areaPx - windowPx) / 2);
        }

        return Math.Clamp(value, areaStart, Math.Max(areaStart, areaStart + areaPx - windowPx));
    }
}
