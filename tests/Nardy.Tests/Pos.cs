namespace Nardy.Tests;

/// <summary>Короткие помощники для расстановки позиций в тестах.</summary>
internal static class Pos
{
    public static readonly PlayerColor White = PlayerColor.White;
    public static readonly PlayerColor Black = PlayerColor.Black;

    /// <summary>Пункт по номеру 1..24 (абсолютная нумерация).</summary>
    public static Point P(int number) => Point.FromNumber(number);

    public static ShortRules Rules() => new();
}
