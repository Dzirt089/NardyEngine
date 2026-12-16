using SkiaSharp;

namespace Nardy.App.Controls;

/// <summary>
/// Геометрия доски: чистая функция от размера, без UI. Ею пользуются и отрисовка, и определение клика.
/// Верхний ряд слева направо — пункты 13..24, нижний — 12..1; бар посередине, дом справа.
/// </summary>
public sealed class BoardLayout
{
    /// <summary>Число колонок пунктов в ряду.</summary>
    public const int ColumnCount = 12;

    /// <summary>Число колонок пунктов в одной половине доски.</summary>
    public const int HalfColumnCount = 6;

    /// <summary>Номер первого пункта верхнего ряда.</summary>
    public const int FirstTopPoint = 13;

    /// <summary>Наибольшее число шашек, рисуемых в стопке без сжатия.</summary>
    public const int MaxVisibleStack = 5;

    private const float BarWidthInColumns = 1f;
    private const float HomeWidthInColumns = 1.3f;
    private const float MarginRatio = 0.02f;
    private const float LabelStripRatio = 0.045f;
    private const float TriangleRatio = 0.42f;
    private const float CheckerWidthRatio = 0.46f;
    private const float DieWidthRatio = 0.8f;
    private const float DieHeightRatio = 0.12f;
    private const float DieGapRatio = 0.25f;
    private const int PointsPerRow = 12;

    /// <summary>Вычисляет геометрию для области заданного размера.</summary>
    /// <param name="width">Ширина, пикселей.</param>
    /// <param name="height">Высота, пикселей.</param>
    public BoardLayout(float width, float height)
    {
        Width = width;
        Height = height;
        Margin = Math.Min(width, height) * MarginRatio;
        LabelStrip = height * LabelStripRatio;
        ColumnWidth = (width - (2 * Margin)) / (ColumnCount + BarWidthInColumns + HomeWidthInColumns);
        BarWidth = ColumnWidth * BarWidthInColumns;
        HomeWidth = ColumnWidth * HomeWidthInColumns;
        Top = Margin + LabelStrip;
        BoardHeight = height - (2 * (Margin + LabelStrip));
        TriangleHeight = BoardHeight * TriangleRatio;
        CheckerRadius = Math.Min(ColumnWidth * CheckerWidthRatio, TriangleHeight / (2 * MaxVisibleStack));
    }

    /// <summary>Ширина области.</summary>
    public float Width { get; }

    /// <summary>Высота области.</summary>
    public float Height { get; }

    /// <summary>Внешнее поле.</summary>
    public float Margin { get; }

    /// <summary>Высота полосы с номерами пунктов над и под доской.</summary>
    public float LabelStrip { get; }

    /// <summary>Ширина колонки пункта.</summary>
    public float ColumnWidth { get; }

    /// <summary>Ширина бара.</summary>
    public float BarWidth { get; }

    /// <summary>Ширина лотка дома.</summary>
    public float HomeWidth { get; }

    /// <summary>Верхняя граница игрового поля.</summary>
    public float Top { get; }

    /// <summary>Высота игрового поля.</summary>
    public float BoardHeight { get; }

    /// <summary>Высота треугольника-пункта.</summary>
    public float TriangleHeight { get; }

    /// <summary>Радиус шашки.</summary>
    public float CheckerRadius { get; }

    /// <summary>Нижняя граница игрового поля.</summary>
    public float Bottom => Top + BoardHeight;

    /// <summary>Пункт лежит в верхнем ряду.</summary>
    /// <param name="number">Номер пункта 1..24.</param>
    /// <returns><see langword="true"/> для пунктов 13..24.</returns>
    public static bool IsTopRow(int number) => number >= FirstTopPoint;

    /// <summary>Индекс колонки пункта слева направо, 0..11.</summary>
    /// <param name="number">Номер пункта 1..24.</param>
    /// <returns>Индекс колонки.</returns>
    public static int ColumnIndex(int number) => IsTopRow(number) ? number - FirstTopPoint : PointsPerRow - number;

    /// <summary>Область колонки пункта (от края доски до вершины треугольника).</summary>
    /// <param name="number">Номер пункта 1..24.</param>
    /// <returns>Прямоугольник.</returns>
    public SKRect PointColumn(int number)
    {
        var left = ColumnLeft(ColumnIndex(number));
        return IsTopRow(number)
            ? new SKRect(left, Top, left + ColumnWidth, Top + TriangleHeight)
            : new SKRect(left, Bottom - TriangleHeight, left + ColumnWidth, Bottom);
    }

    /// <summary>Область бара на всю высоту поля.</summary>
    public SKRect BarRect
    {
        get
        {
            var left = Margin + (HalfColumnCount * ColumnWidth);
            return new SKRect(left, Top, left + BarWidth, Bottom);
        }
    }

    /// <summary>Область лотка дома на всю высоту поля.</summary>
    public SKRect HomeRect
    {
        get
        {
            var left = Margin + (ColumnCount * ColumnWidth) + BarWidth;
            return new SKRect(left, Top, left + HomeWidth, Bottom);
        }
    }

    /// <summary>Область кубика в центральной полосе правой половины доски.</summary>
    /// <param name="index">Номер кубика слева направо.</param>
    /// <param name="count">Сколько кубиков показано.</param>
    /// <returns>Квадрат кубика.</returns>
    public SKRect DieRect(int index, int count)
    {
        var size = Math.Min(ColumnWidth * DieWidthRatio, BoardHeight * DieHeightRatio);
        var gap = size * DieGapRatio;
        var total = (count * size) + ((count - 1) * gap);
        var halfLeft = Margin + ((HalfColumnCount * ColumnWidth) + BarWidth);
        var halfWidth = HalfColumnCount * ColumnWidth;
        var left = halfLeft + ((halfWidth - total) / 2) + (index * (size + gap));
        var top = Top + ((BoardHeight - size) / 2);
        return new SKRect(left, top, left + size, top + size);
    }

    /// <summary>Что находится в точке.</summary>
    /// <param name="x">Координата X.</param>
    /// <param name="y">Координата Y.</param>
    /// <returns>Попадание или <see langword="null"/>, если точка вне активных областей.</returns>
    public BoardHit? HitTest(float x, float y)
    {
        for (var number = 1; number <= Nardy.Core.Point.Count; number++)
        {
            if (PointColumn(number).Contains(x, y))
            {
                return BoardHit.OfPoint(number);
            }
        }

        if (BarRect.Contains(x, y))
        {
            return BoardHit.Bar;
        }

        return HomeRect.Contains(x, y) ? BoardHit.Home : null;
    }

    private float ColumnLeft(int columnIndex) =>
        Margin + (columnIndex * ColumnWidth) + (columnIndex >= HalfColumnCount ? BarWidth : 0f);
}
