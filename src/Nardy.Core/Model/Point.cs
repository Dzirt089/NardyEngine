namespace Nardy.Core;

/// <summary>
/// Пункт доски в абсолютной нумерации. <see cref="Index"/> — 0..23, <see cref="Number"/> — 1..24 (как в нотации нард).
/// <c>default(Point)</c> — валидный пункт 1 (AGENTS.md §2), а не «нет значения».
/// </summary>
public readonly record struct Point
{
    /// <summary>Число пунктов на доске.</summary>
    public const int Count = 24;

    private Point(int index)
    {
        Index = index;
    }

    /// <summary>Индекс пункта, 0..23.</summary>
    public int Index { get; }

    /// <summary>Номер пункта, 1..24.</summary>
    public int Number => Index + 1;

    /// <summary>Создаёт пункт по индексу.</summary>
    /// <param name="index">Индекс 0..23.</param>
    /// <returns>Пункт.</returns>
    /// <exception cref="DomainException">Индекс вне доски.</exception>
    public static Point FromIndex(int index)
    {
        if (index < 0 || index >= Count)
        {
            throw new DomainException($"Пункт с индексом {index} находится вне доски (допустимо 0..{Count - 1}).");
        }

        return new Point(index);
    }

    /// <summary>Создаёт пункт по номеру.</summary>
    /// <param name="number">Номер 1..24.</param>
    /// <returns>Пункт.</returns>
    /// <exception cref="DomainException">Номер вне доски.</exception>
    public static Point FromNumber(int number) => FromIndex(number - 1);

    /// <summary>Пробует создать пункт по номеру, не бросая исключение (для пользовательского ввода).</summary>
    /// <param name="number">Номер 1..24.</param>
    /// <returns>Пункт или отказ.</returns>
    public static Result<Point> TryFromNumber(int number) =>
        number < 1 || number > Count
            ? Result<Point>.Fail($"Пункт {number} находится вне доски (допустимо 1..{Count}).")
            : Result<Point>.Ok(new Point(number - 1));

    /// <inheritdoc />
    public override string ToString() => Number.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
