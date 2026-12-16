namespace Nardy.Core;

/// <summary>
/// Правила длинных нард. Обе стороны идут в одном направлении по кругу доски. «Собственный номер» пункта игрока:
/// 24 — голова, 1..6 — дом. Для Белых он равен номеру пункта (голова — пункт 24), для Чёрных сдвинут на половину доски
/// (голова — пункт 12, дом — пункты 13..18). Допущение геометрии зафиксировано в D-008; вся привязка к доске
/// сосредоточена в <see cref="OwnNumber"/> и <see cref="ToPoint"/>.
/// </summary>
public sealed class LongRules : IRules
{
    /// <summary>Число пунктов дома.</summary>
    public const int HomeSize = 6;
    private const int OwnPointCount = Point.Count;

    /// <summary>Собственный номер головы.</summary>
    public const int HeadOwnNumber = Point.Count;

    
    /// <summary>Число пунктов подряд, при котором шашка заперта, а блок запрещён.</summary>
    public const int BlockLength = 6;

    private const int BlackShift = Point.Count / 2 - 1;
    private const int RegularHeadSteps = 1;
    private const int ExceptionalHeadSteps = 2;

    /// <summary>Значения дубля первого броска, при которых с головы можно сыграть две шашки.</summary>
    private static readonly int[] HeadExceptionDoubles = [3, 4, 6];

    private readonly LongMoveGenerator _generator;

    /// <summary>Создаёт набор правил длинных нард.</summary>
    public LongRules()
    {
        _generator = new LongMoveGenerator(this);
    }

    /// <inheritdoc />
    public NardyVariant Variant => NardyVariant.Long;

    /// <inheritdoc />
    public IMoveGenerator MoveGenerator => _generator;

    /// <inheritdoc />
    public Board CreateInitialBoard()
    {
        var board = Board.CreateEmpty();
        foreach (var color in new[] { PlayerColor.White, PlayerColor.Black })
        {
            board = board.WithPoint(ToPoint(color, HeadOwnNumber), color, Board.CheckersPerPlayer);
        }

        return board;
    }

    /// <inheritdoc />
    public IReadOnlyList<Move> GetStepMoves(Board board, PlayerColor player, int die)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(player);

        var moves = new List<Move>();
        if (die < Dice.MinValue || die > Dice.MaxValue || board.BarCount(player) > 0)
        {
            return moves.AsReadOnly();
        }

        var opponent = player.Opponent();
        var canBearOff = AllInHome(board, player);
        for (var own = OwnPointCount; own >= 1; own--)
        {
            var from = ToPoint(player, own);
            if (board.GetCheckers(from, player) == 0)
            {
                continue;
            }

            var destination = own - die;
            if (destination >= 1)
            {
                var to = ToPoint(player, destination);
                var isHead = own == HeadOwnNumber;
                if (board.GetCheckers(to, opponent) > 0
                    || (isHead && !HeadStepAllowed(board, player))
                    || CreatesForbiddenBlock(board, player, from, to))
                {
                    continue;
                }

                var step = Move.Play(from, to, die);
                moves.Add(isHead ? step.AsHeadStep(false) : step);
            }
            else if (canBearOff && (destination == 0 || !HasCheckerFurther(board, player, own)))
            {
                moves.Add(Move.BearOff(from, die));
            }
        }

        return moves.AsReadOnly();
    }

    /// <inheritdoc />
    public Result<Unit> ValidateStep(Board board, PlayerColor player, Move move)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(player);

        if (move.IsNone)
        {
            return Result<Unit>.Fail("Ход не задан.");
        }

        if (move.IsPass)
        {
            return Result<Unit>.Fail("Пропуск хода допустим только при отсутствии легальных ходов.");
        }

        if (GetStepMoves(board, player, move.Die).Contains(move))
        {
            return Result<Unit>.Ok(Unit.Value);
        }

        return Result<Unit>.Fail(ExplainRefusal(board, player, move));
    }

    /// <inheritdoc />
    public bool HasWon(Board board, PlayerColor player)
    {
        ArgumentNullException.ThrowIfNull(board);
        return board.HomeCount(player) == Board.CheckersPerPlayer;
    }

    /// <summary>Собственный номер пункта для игрока (24 — голова, 1..6 — дом).</summary>
    /// <param name="player">Игрок.</param>
    /// <param name="point">Пункт доски.</param>
    /// <returns>Номер 1..24.</returns>
    public static int OwnNumber(PlayerColor player, Point point) =>
        ReferenceEquals(player, PlayerColor.White)
            ? point.Number
            : ((point.Number + BlackShift) % OwnPointCount) + 1;

    /// <summary>Пункт по собственному номеру игрока.</summary>
    /// <param name="player">Игрок.</param>
    /// <param name="ownNumber">Собственный номер 1..24.</param>
    /// <returns>Пункт доски.</returns>
    public static Point ToPoint(PlayerColor player, int ownNumber) =>
        Point.FromNumber(
            ReferenceEquals(player, PlayerColor.White)
                ? ownNumber
                : ((ownNumber + BlackShift) % OwnPointCount) + 1);

    /// <summary>
    /// Открывает ли шаг с головы право на второй шаг с головы: первый ход игрока (все шашки на голове, с неё ещё
    /// никто не ходил) и дубль 3-3, 4-4 или 6-6, из которого пока не сыграно ни одного кубика.
    /// </summary>
    internal bool OpensExtraHeadStep(Board board, PlayerColor player, int die, IReadOnlyList<int> remainingDice)
    {
        var allOnHead = board.GetCheckers(ToPoint(player, HeadOwnNumber), player) == Board.CheckersPerPlayer;
        return allOnHead
            && board.HeadStepsTaken(player) == 0
            && remainingDice.Count == Dice.DoubleMoveCount
            && Array.IndexOf(HeadExceptionDoubles, die) >= 0;
    }

    private static bool HeadStepAllowed(Board board, PlayerColor player)
    {
        var allowed = board.ExtraHeadStepGranted(player) ? ExceptionalHeadSteps : RegularHeadSteps;
        return board.HeadStepsTaken(player) < allowed;
    }

    /// <summary>
    /// Запрещено строить блок из шести подряд идущих пунктов, если впереди него нет ни одной шашки соперника.
    /// Блок считается по дорожке соперника, потому что именно ему он преграждает путь. Проверяется только шаг,
    /// который занимает свободный пункт.
    /// </summary>
    private static bool CreatesForbiddenBlock(Board board, PlayerColor player, Point from, Point to)
    {
        if (board.GetCheckers(to, player) > 0)
        {
            return false;
        }

        var opponent = player.Opponent();
        bool Occupied(int opponentOwn)
        {
            var point = ToPoint(opponent, opponentOwn);
            var count = board.GetCheckers(point, player);
            if (point == from)
            {
                count--;
            }

            if (point == to)
            {
                count++;
            }

            return count > 0;
        }

        var destination = OwnNumber(opponent, to);
        var low = destination;
        while (low > 1 && Occupied(low - 1))
        {
            low--;
        }

        var high = destination;
        while (high < OwnPointCount && Occupied(high + 1))
        {
            high++;
        }

        if (high - low + 1 < BlockLength || board.HomeCount(opponent) > 0)
        {
            return false;
        }

        // Впереди блока (с меньшим собственным номером соперника) должна стоять хотя бы одна шашка соперника.
        for (var own = 1; own < low; own++)
        {
            if (board.GetCheckers(ToPoint(opponent, own), opponent) > 0)
            {
                return false;
            }
        }

        return true;
    }

    private static bool AllInHome(Board board, PlayerColor player)
    {
        if (board.BarCount(player) > 0)
        {
            return false;
        }

        for (var own = HomeSize + 1; own <= OwnPointCount; own++)
        {
            if (board.GetCheckers(ToPoint(player, own), player) > 0)
            {
                return false;
            }
        }

        return true;
    }

    private static bool HasCheckerFurther(Board board, PlayerColor player, int own)
    {
        for (var further = own + 1; further <= HomeSize; further++)
        {
            if (board.GetCheckers(ToPoint(player, further), player) > 0)
            {
                return true;
            }
        }

        return false;
    }

    private static string ExplainRefusal(Board board, PlayerColor player, Move move)
    {
        if (move.Die < Dice.MinValue || move.Die > Dice.MaxValue)
        {
            return "Значение кубика в ходе указано неверно.";
        }

        if (move.IsBarEntry || board.BarCount(player) > 0)
        {
            return "В длинных нардах бара нет.";
        }

        if (board.GetCheckers(move.From, player) == 0)
        {
            return $"На пункте {move.From} нет шашки этого игрока.";
        }

        var own = OwnNumber(player, move.From);
        if (move.IsBearOff)
        {
            if (!AllInHome(board, player))
            {
                return "Выбрасывать шашки можно только когда все они в доме.";
            }

            if (own < move.Die && HasCheckerFurther(board, player, own))
            {
                return "Выбрасывание с меньшего пункта запрещено, пока есть шашки дальше от края.";
            }

            return "Этим кубиком шашку с этого пункта выбросить нельзя.";
        }

        var destination = own - move.Die;
        if (destination < 1)
        {
            return "Шашка выходит за пределы дорожки: выбрасывать можно только из дома, когда все шашки в доме.";
        }

        var to = ToPoint(player, destination);
        if (move.To != to)
        {
            return "Ход не соответствует значению кубика.";
        }

        if (board.GetCheckers(to, player.Opponent()) > 0)
        {
            return $"Пункт {to} занят шашкой соперника: ставить на него нельзя.";
        }

        if (own == HeadOwnNumber && !HeadStepAllowed(board, player))
        {
            return "С головы за один ход можно снять только одну шашку.";
        }

        return CreatesForbiddenBlock(board, player, move.From, to)
            ? "Нельзя строить блок из шести пунктов подряд, если впереди нет шашки соперника."
            : "Ход недопустим.";
    }
}
