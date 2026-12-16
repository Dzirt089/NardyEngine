namespace Nardy.Core;

/// <summary>
/// Результат броска двух кубиков. Допустимые значения 1..6. <c>default(Dice)</c> невалиден (<see cref="IsValid"/> = false).
/// </summary>
public readonly record struct Dice
{
    /// <summary>Наименьшая грань.</summary>
    public const int MinValue = 1;

    /// <summary>Наибольшая грань.</summary>
    public const int MaxValue = 6;

    /// <summary>Число ходов при дубле.</summary>
    public const int DoubleMoveCount = 4;

    private Dice(int first, int second)
    {
        First = first;
        Second = second;
    }

    /// <summary>Первый кубик.</summary>
    public int First { get; }

    /// <summary>Второй кубик.</summary>
    public int Second { get; }

    /// <summary>Выпал дубль: четыре хода одним значением.</summary>
    public bool IsDouble => First == Second;

    /// <summary>Оба значения лежат в 1..6.</summary>
    public bool IsValid => IsFace(First) && IsFace(Second);

    /// <summary>Создаёт бросок из заданных значений.</summary>
    /// <param name="first">Первый кубик, 1..6.</param>
    /// <param name="second">Второй кубик, 1..6.</param>
    /// <returns>Бросок.</returns>
    /// <exception cref="DomainException">Значение вне 1..6.</exception>
    public static Dice Of(int first, int second)
    {
        var result = TryCreate(first, second);
        return result.IsSuccess ? result.Value : throw new DomainException(result.Error);
    }

    /// <summary>Пробует создать бросок из заданных значений.</summary>
    /// <param name="first">Первый кубик.</param>
    /// <param name="second">Второй кубик.</param>
    /// <returns>Бросок или отказ.</returns>
    public static Result<Dice> TryCreate(int first, int second) =>
        IsFace(first) && IsFace(second)
            ? Result<Dice>.Ok(new Dice(first, second))
            : Result<Dice>.Fail($"Значения кубиков должны быть от {MinValue} до {MaxValue}, получено {first} и {second}.");

    /// <summary>Бросает два кубика. Генератор приходит снаружи, чтобы бросок был воспроизводим при фиксированном seed.</summary>
    /// <param name="random">Источник случайности.</param>
    /// <returns>Бросок.</returns>
    public static Dice Roll(Random random)
    {
        ArgumentNullException.ThrowIfNull(random);
        var first = random.Next(MinValue, MaxValue + 1);
        var second = random.Next(MinValue, MaxValue + 1);
        return new Dice(first, second);
    }

    /// <summary>Значения, которыми нужно сыграть: два для обычного броска, четыре для дубля.</summary>
    /// <returns>Неизменяемый список значений.</returns>
    public IReadOnlyList<int> Values() =>
        IsDouble
            ? Array.AsReadOnly(new[] { First, First, First, First })
            : Array.AsReadOnly(new[] { First, Second });

    /// <inheritdoc />
    public override string ToString() => $"{First}-{Second}";

    private static bool IsFace(int value) => value is >= MinValue and <= MaxValue;
}
