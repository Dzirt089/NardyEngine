namespace Nardy.App.Controls;

/// <summary>Что находится под указателем на доске.</summary>
public enum BoardHitKind
{
    /// <summary>Один из 24 пунктов.</summary>
    Point,

    /// <summary>Бар.</summary>
    Bar,

    /// <summary>Дом (лоток выброшенных шашек).</summary>
    Home,
}

/// <summary>Попадание указателя в область доски.</summary>
/// <param name="Kind">Вид области.</param>
/// <param name="PointNumber">Номер пункта 1..24 для <see cref="BoardHitKind.Point"/>, иначе 0.</param>
public readonly record struct BoardHit(BoardHitKind Kind, int PointNumber)
{
    /// <summary>Попадание в бар.</summary>
    public static BoardHit Bar => new(BoardHitKind.Bar, 0);

    /// <summary>Попадание в дом.</summary>
    public static BoardHit Home => new(BoardHitKind.Home, 0);

    /// <summary>Попадание в пункт.</summary>
    /// <param name="number">Номер пункта 1..24.</param>
    /// <returns>Попадание.</returns>
    public static BoardHit OfPoint(int number) => new(BoardHitKind.Point, number);
}
