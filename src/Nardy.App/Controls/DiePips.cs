namespace Nardy.App.Controls;

/// <summary>Расположение точек (pips) на грани кубика в единичном квадрате: классическая раскладка 1..6.</summary>
public static class DiePips
{
    private const float Near = 0.27f;
    private const float Middle = 0.5f;
    private const float Far = 0.73f;

    /// <summary>Точки грани: координаты центров от 0 до 1 слева направо и сверху вниз.</summary>
    /// <param name="value">Значение кубика, 1..6.</param>
    /// <returns>Координаты центров точек.</returns>
    public static IReadOnlyList<(float X, float Y)> Positions(int value)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value, 6);

        var pips = new List<(float X, float Y)>();
        if (value % 2 == 1)
        {
            pips.Add((Middle, Middle));
        }

        if (value >= 2)
        {
            pips.Add((Near, Near));
            pips.Add((Far, Far));
        }

        if (value >= 4)
        {
            pips.Add((Far, Near));
            pips.Add((Near, Far));
        }

        if (value == 6)
        {
            pips.Add((Near, Middle));
            pips.Add((Far, Middle));
        }

        return pips.AsReadOnly();
    }
}
