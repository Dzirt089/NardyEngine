namespace Nardy.Core;

/// <summary>
/// Доска: 24 пункта, бар и дом каждого цвета. Публичный API иммутабелен (<see cref="ApplyMove"/> возвращает новую доску);
/// для скорости AI предусмотрены <see cref="Clone"/> и <see cref="MakeMove"/> (мутация на месте, только у владельца клона).
/// </summary>
/// <remarks>
/// Хранилище — плоский <c>sbyte[32]</c> (D-004: 28 базовых ячеек + 4 ячейки головы D-008): ячейки 0..23 — пункты (Белые со знаком «+», Чёрные «−»),
/// 24/25 — бар Белых/Чёрных, 26/27 — дом Белых/Чёрных (неотрицательные счётчики), 28/29 — шаги с головы в текущем ходе
/// Белых/Чёрных, 30/31 — разрешён ли им второй шаг с головы (счётчики хода нужны только длинным нардам и сами
/// сбрасываются, когда ходит или пасует соперник). Массив наружу не отдаётся.
/// </remarks>
public sealed class Board : IEquatable<Board>
{
    /// <summary>Число шашек у каждого игрока.</summary>
    public const int CheckersPerPlayer = 15;

    private const int WhiteBarCell = Point.Count;
    private const int BlackBarCell = Point.Count + 1;
    private const int WhiteHomeCell = Point.Count + 2;
    private const int BlackHomeCell = Point.Count + 3;
    private const int WhiteHeadStepsCell = Point.Count + 4;
    private const int BlackHeadStepsCell = Point.Count + 5;
    private const int WhiteExtraHeadCell = Point.Count + 6;
    private const int BlackExtraHeadCell = Point.Count + 7;
    private const int CellCount = Point.Count + 8;

    /// <summary>Сколько шашек соперника делают пункт закрытым.</summary>
    private const int ClosedThreshold = 2;

    private readonly sbyte[] _cells;

    private Board(sbyte[] cells)
    {
        _cells = cells;
    }

    /// <summary>Создаёт пустую доску (для построения позиций и тестов).</summary>
    /// <returns>Доска без шашек.</returns>
    public static Board CreateEmpty() => new(new sbyte[CellCount]);

    /// <summary>Число шашек цвета на пункте (0, если там нет шашек этого цвета).</summary>
    /// <param name="point">Пункт.</param>
    /// <param name="color">Цвет.</param>
    /// <returns>Количество шашек.</returns>
    public int GetCheckers(Point point, PlayerColor color)
    {
        ArgumentNullException.ThrowIfNull(color);
        int value = _cells[point.Index];
        return ReferenceEquals(color, PlayerColor.White)
            ? Math.Max(value, 0)
            : Math.Max(-value, 0);
    }

    /// <summary>Владелец шашек на пункте.</summary>
    /// <param name="point">Пункт.</param>
    /// <returns>Цвет или <see langword="null"/>, если пункт пуст.</returns>
    public PlayerColor? GetOwner(Point point)
    {
        int value = _cells[point.Index];
        if (value > 0)
        {
            return PlayerColor.White;
        }

        return value < 0 ? PlayerColor.Black : null;
    }

    /// <summary>Закрыт ли пункт для игрока: там стоят две и более шашки его соперника.</summary>
    /// <param name="point">Пункт.</param>
    /// <param name="player">Игрок, который хочет попасть на пункт.</param>
    /// <returns><see langword="true"/>, если пункт закрыт.</returns>
    public bool IsClosedFor(Point point, PlayerColor player)
    {
        ArgumentNullException.ThrowIfNull(player);
        return GetCheckers(point, player.Opponent()) >= ClosedThreshold;
    }

    /// <summary>Число шашек цвета на баре.</summary>
    /// <param name="color">Цвет.</param>
    /// <returns>Количество.</returns>
    public int BarCount(PlayerColor color) => _cells[BarCell(color)];

    /// <summary>Число выброшенных шашек цвета (в доме).</summary>
    /// <param name="color">Цвет.</param>
    /// <returns>Количество.</returns>
    public int HomeCount(PlayerColor color) => _cells[HomeCell(color)];

    /// <summary>Сколько шагов с головы цвет уже сделал в текущем ходе (только длинные нарды).</summary>
    /// <param name="color">Цвет.</param>
    /// <returns>Количество шагов.</returns>
    public int HeadStepsTaken(PlayerColor color) => _cells[HeadStepsCell(color)];

    /// <summary>Разрешён ли цвету в текущем ходе второй шаг с головы (первый бросок 3-3, 4-4, 6-6).</summary>
    /// <param name="color">Цвет.</param>
    /// <returns><see langword="true"/>, если второй шаг разрешён.</returns>
    public bool ExtraHeadStepGranted(PlayerColor color) => _cells[ExtraHeadCell(color)] != 0;

    /// <summary>Всего шашек цвета: на пунктах, на баре и в доме.</summary>
    /// <param name="color">Цвет.</param>
    /// <returns>Количество.</returns>
    public int TotalCheckers(PlayerColor color)
    {
        var total = BarCount(color) + HomeCount(color);
        for (var index = 0; index < Point.Count; index++)
        {
            total += GetCheckers(Point.FromIndex(index), color);
        }

        return total;
    }

    /// <summary>Возвращает доску с заданным числом шашек цвета на пункте; прежнее содержимое пункта заменяется.</summary>
    /// <param name="point">Пункт.</param>
    /// <param name="color">Цвет.</param>
    /// <param name="count">Число шашек, 0..15.</param>
    /// <returns>Новая доска.</returns>
    /// <exception cref="DomainException">Нарушен инвариант: больше 15 шашек цвета.</exception>
    public Board WithPoint(Point point, PlayerColor color, int count)
    {
        var board = Clone();
        board._cells[point.Index] = 0;
        board._cells[point.Index] = (sbyte)(ReferenceEquals(color, PlayerColor.White) ? count : -count);
        board.EnsureCounts(color, count);
        return board;
    }

    /// <summary>Возвращает доску с заданным числом шашек цвета на баре.</summary>
    /// <param name="color">Цвет.</param>
    /// <param name="count">Число шашек, 0..15.</param>
    /// <returns>Новая доска.</returns>
    /// <exception cref="DomainException">Нарушен инвариант: больше 15 шашек цвета.</exception>
    public Board WithBar(PlayerColor color, int count)
    {
        var board = Clone();
        board._cells[BarCell(color)] = (sbyte)count;
        board.EnsureCounts(color, count);
        return board;
    }

    /// <summary>Возвращает доску с заданным числом выброшенных шашек цвета.</summary>
    /// <param name="color">Цвет.</param>
    /// <param name="count">Число шашек, 0..15.</param>
    /// <returns>Новая доска.</returns>
    /// <exception cref="DomainException">Нарушен инвариант: больше 15 шашек цвета.</exception>
    public Board WithHome(PlayerColor color, int count)
    {
        var board = Clone();
        board._cells[HomeCell(color)] = (sbyte)count;
        board.EnsureCounts(color, count);
        return board;
    }

    /// <summary>Независимая копия доски (для AI: копия принадлежит вызывающему и может изменяться через <see cref="MakeMove"/>).</summary>
    /// <returns>Копия.</returns>
    public Board Clone() => new((sbyte[])_cells.Clone());

    /// <summary>
    /// Механическая проверка хода: есть ли что двигать и не закрыт ли пункт назначения.
    /// Правила варианта (приоритет бара, выбрасывание, проход) проверяет <see cref="IRules"/>.
    /// </summary>
    /// <param name="move">Ход.</param>
    /// <param name="player">Игрок, делающий ход.</param>
    /// <returns>Успех или причина отказа на русском языке; исключений не бросает.</returns>
    public Result<Unit> IsLegal(Move move, PlayerColor player)
    {
        ArgumentNullException.ThrowIfNull(player);

        if (move.IsNone)
        {
            return Result<Unit>.Fail("Ход не задан.");
        }

        if (move.IsPass)
        {
            return Result<Unit>.Ok(Unit.Value);
        }

        if (move.IsBarEntry)
        {
            if (BarCount(player) == 0)
            {
                return Result<Unit>.Fail("На баре нет шашек для ввода.");
            }
        }
        else if (GetCheckers(move.From, player) == 0)
        {
            return Result<Unit>.Fail($"На пункте {move.From} нет шашки этого игрока.");
        }

        if (!move.IsBearOff && IsClosedFor(move.To, player))
        {
            return Result<Unit>.Fail($"Пункт {move.To} закрыт: на нём две или более шашки соперника.");
        }

        return Result<Unit>.Ok(Unit.Value);
    }

    /// <summary>Применяет ход и возвращает новую доску; текущая не меняется.</summary>
    /// <param name="move">Ход.</param>
    /// <param name="player">Игрок, делающий ход (<see cref="Move"/> цвета не хранит).</param>
    /// <returns>Новая доска.</returns>
    /// <exception cref="DomainException">Ход не задан или механически невозможен.</exception>
    public Board ApplyMove(Move move, PlayerColor player)
    {
        var board = Clone();
        board.MakeMove(move, player);
        return board;
    }

    /// <summary>
    /// Применяет ход на месте. Для AI-перебора на собственной копии (<see cref="Clone"/>); одна шашка соперника на пункте
    /// назначения бьётся и уходит на его бар.
    /// </summary>
    /// <param name="move">Ход.</param>
    /// <param name="player">Игрок, делающий ход.</param>
    /// <exception cref="DomainException">Ход не задан или механически невозможен — правила не должны были его допустить.</exception>
    public void MakeMove(Move move, PlayerColor player)
    {
        var legality = IsLegal(move, player);
        if (legality.IsFailure)
        {
            throw new DomainException(legality.Error);
        }

        // Ход или пропуск игрока завершает очередь соперника: его счётчики шагов с головы обнуляются.
        var opponentColor = player.Opponent();
        _cells[HeadStepsCell(opponentColor)] = 0;
        _cells[ExtraHeadCell(opponentColor)] = 0;

        if (move.IsPass)
        {
            return;
        }

        if (move.IsHeadStep)
        {
            _cells[HeadStepsCell(player)]++;
            if (move.GrantsExtraHeadStep)
            {
                _cells[ExtraHeadCell(player)] = 1;
            }
        }

        if (move.IsBarEntry)
        {
            _cells[BarCell(player)]--;
        }
        else
        {
            RemoveChecker(move.From, player);
        }

        if (move.IsBearOff)
        {
            _cells[HomeCell(player)]++;
            return;
        }

        var opponent = player.Opponent();
        if (GetCheckers(move.To, opponent) == 1)
        {
            _cells[move.To.Index] = 0;
            _cells[BarCell(opponent)]++;
        }

        AddChecker(move.To, player);
    }

    /// <inheritdoc />
    public bool Equals(Board? other) =>
        other is not null && _cells.AsSpan().SequenceEqual(other._cells);

    /// <inheritdoc />
    public override bool Equals(object? obj) => Equals(obj as Board);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var cell in _cells)
        {
            hash.Add(cell);
        }

        return hash.ToHashCode();
    }

    private static int BarCell(PlayerColor color)
    {
        ArgumentNullException.ThrowIfNull(color);
        return ReferenceEquals(color, PlayerColor.White) ? WhiteBarCell : BlackBarCell;
    }

    private static int HeadStepsCell(PlayerColor color)
    {
        ArgumentNullException.ThrowIfNull(color);
        return ReferenceEquals(color, PlayerColor.White) ? WhiteHeadStepsCell : BlackHeadStepsCell;
    }

    private static int ExtraHeadCell(PlayerColor color)
    {
        ArgumentNullException.ThrowIfNull(color);
        return ReferenceEquals(color, PlayerColor.White) ? WhiteExtraHeadCell : BlackExtraHeadCell;
    }

    private static int HomeCell(PlayerColor color)
    {
        ArgumentNullException.ThrowIfNull(color);
        return ReferenceEquals(color, PlayerColor.White) ? WhiteHomeCell : BlackHomeCell;
    }

    private void EnsureCounts(PlayerColor color, int requested)
    {
        if (requested < 0 || requested > CheckersPerPlayer)
        {
            throw new DomainException($"Число шашек должно быть от 0 до {CheckersPerPlayer}, получено {requested}.");
        }

        var total = TotalCheckers(color);
        if (total > CheckersPerPlayer)
        {
            throw new DomainException($"У игрока не может быть больше {CheckersPerPlayer} шашек, получилось {total}.");
        }
    }

    private void RemoveChecker(Point point, PlayerColor color)
    {
        _cells[point.Index] += (sbyte)(ReferenceEquals(color, PlayerColor.White) ? -1 : 1);
    }

    private void AddChecker(Point point, PlayerColor color)
    {
        _cells[point.Index] += (sbyte)(ReferenceEquals(color, PlayerColor.White) ? 1 : -1);
    }
}
