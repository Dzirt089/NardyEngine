namespace Nardy.Core;

/// <summary>
/// Один ход одной шашки на значение одного кубика (или пропуск хода). Создаётся только фабриками.
/// </summary>
/// <remarks>
/// Пункты задаются в абсолютной нумерации. Для ввода с бара <see cref="From"/>, для выбрасывания <see cref="To"/>
/// равны <c>default</c> и не имеют значения — смысл определяют признаки <see cref="IsBarEntry"/> и <see cref="IsBearOff"/>.
/// </remarks>
public readonly record struct Move
{
    private Move(Point from, Point to, int die, bool isBarEntry, bool isBearOff, bool isPass, bool isHeadStep = false, bool grantsExtraHeadStep = false)
    {
        From = from;
        To = to;
        Die = die;
        IsBarEntry = isBarEntry;
        IsBearOff = isBearOff;
        IsPass = isPass;
        IsHeadStep = isHeadStep;
        GrantsExtraHeadStep = grantsExtraHeadStep;
    }

    /// <summary>Пункт, откуда идёт шашка (не значим при вводе с бара).</summary>
    public Point From { get; }

    /// <summary>Пункт назначения (не значим при выбрасывании).</summary>
    public Point To { get; }

    /// <summary>Значение кубика, которым сыгран ход; 0 у <see cref="Pass"/> и <see cref="None"/>.</summary>
    public int Die { get; }

    /// <summary>Ход вводит шашку с бара.</summary>
    public bool IsBarEntry { get; }

    /// <summary>Ход выбрасывает шашку с доски в дом.</summary>
    public bool IsBearOff { get; }

    /// <summary>Пропуск хода при отсутствии легальных ходов.</summary>
    public bool IsPass { get; }

    /// <summary>
    /// Шаг шашкой с «головы» (длинные нарды). Доска считает такие шаги в течение хода, чтобы правило
    /// «с головы — одна шашка за ход» работало без знания о предыдущих шагах. Равенство ходов признак не учитывает.
    /// </summary>
    public bool IsHeadStep { get; }

    /// <summary>
    /// Шаг с головы, после которого в этом ходе разрешён ещё один шаг с головы (первый бросок 3-3, 4-4, 6-6).
    /// Равенство ходов признак не учитывает.
    /// </summary>
    public bool GrantsExtraHeadStep { get; }

    /// <summary>«Хода нет» — значение по умолчанию. Не путать с <see cref="Pass"/>.</summary>
    public static Move None => default;

    /// <summary>Признак значения <see cref="None"/>.</summary>
    public bool IsNone => !IsPass && Die == 0;

    /// <summary>Обычный ход по доске.</summary>
    /// <param name="from">Исходный пункт.</param>
    /// <param name="to">Пункт назначения.</param>
    /// <param name="die">Значение кубика, 1..6.</param>
    /// <returns>Ход.</returns>
    public static Move Play(Point from, Point to, int die) =>
        new(from, to, ValidateDie(die), false, false, false);

    /// <summary>Ввод шашки с бара.</summary>
    /// <param name="to">Пункт, куда вводится шашка.</param>
    /// <param name="die">Значение кубика, 1..6.</param>
    /// <returns>Ход.</returns>
    public static Move BarEntry(Point to, int die) =>
        new(default, to, ValidateDie(die), true, false, false);

    /// <summary>Выбрасывание шашки с доски.</summary>
    /// <param name="from">Пункт, с которого выбрасывается шашка.</param>
    /// <param name="die">Значение кубика, 1..6 (при выбрасывании «с большего» больше расстояния до края).</param>
    /// <returns>Ход.</returns>
    public static Move BearOff(Point from, int die) =>
        new(from, default, ValidateDie(die), false, true, false);

    /// <summary>Пропуск хода.</summary>
    /// <returns>Ход-пропуск.</returns>
    public static Move Pass() => new(default, default, 0, false, false, true);

    /// <summary>Тот же ход, помеченный как шаг с головы (используется правилами длинных нард).</summary>
    /// <param name="grantsExtraHeadStep">Разрешает ли этот шаг ещё один шаг с головы в этом же ходе.</param>
    /// <returns>Копия хода с признаками головы.</returns>
    public Move AsHeadStep(bool grantsExtraHeadStep) =>
        new(From, To, Die, IsBarEntry, IsBearOff, IsPass, true, grantsExtraHeadStep);

    /// <summary>Равенство по сути хода: признаки головы в сравнении не участвуют, поэтому ход, собранный интерфейсом, находится среди легальных.</summary>
    /// <param name="other">Другой ход.</param>
    /// <returns><see langword="true"/>, если ходы совпадают по пунктам, кубику и виду.</returns>
    public bool Equals(Move other) =>
        From == other.From && To == other.To && Die == other.Die
        && IsBarEntry == other.IsBarEntry && IsBearOff == other.IsBearOff && IsPass == other.IsPass;

    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(From, To, Die, IsBarEntry, IsBearOff, IsPass);

    /// <inheritdoc />
    public override string ToString()
    {
        if (IsPass)
        {
            return "пропуск";
        }

        if (IsNone)
        {
            return "нет хода";
        }

        if (IsBarEntry)
        {
            return $"бар/{To} ({Die})";
        }

        return IsBearOff ? $"{From}/выброс ({Die})" : $"{From}/{To} ({Die})";
    }

    private static int ValidateDie(int die) =>
        die is >= Dice.MinValue and <= Dice.MaxValue
            ? die
            : throw new DomainException($"Значение кубика в ходе должно быть от {Dice.MinValue} до {Dice.MaxValue}, получено {die}.");
}
