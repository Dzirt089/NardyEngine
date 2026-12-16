namespace Nardy.Core;

/// <summary>
/// Правила коротких нард. Внутри используется «собственный номер» пункта игрока: шашки любого цвета идут по убыванию
/// собственного номера от 24 к 1, дом — 1..6. Для Белых собственный номер равен номеру пункта, для Чёрных — 25 − номер.
/// </summary>
public sealed class ShortRules : IRules
{
    private const int HomeSize = 6;
    private const int OwnPointCount = Point.Count;
    private const int BarEntryBase = Point.Count + 1;

    /// <summary>Стартовая расстановка в собственных номерах: (пункт, число шашек).</summary>
    private static readonly (int OwnNumber, int Count)[] StartLayout = [(24, 2), (13, 5), (8, 3), (6, 5)];

    private readonly ShortMoveGenerator _generator;
    private readonly bool _closedPointBlocksPassage;

    /// <summary>Создаёт набор правил коротких нард по правилам проекта (закрытый пункт непроходим).</summary>
    public ShortRules()
        : this(true)
    {
    }

    /// <summary>Создаёт набор правил коротких нард.</summary>
    /// <param name="closedPointBlocksPassage">
    /// <see langword="true"/> — закрытый пункт нельзя ни занять, ни пройти (NARDY_RULES.md, значение по умолчанию);
    /// <see langword="false"/> — как в международных правилах: закрытый пункт запрещает только остановку на нём,
    /// через него можно перепрыгнуть. Строгий вариант допускает вечную взаимную блокировку обеих сторон.
    /// </param>
    public ShortRules(bool closedPointBlocksPassage)
    {
        _closedPointBlocksPassage = closedPointBlocksPassage;
        _generator = new ShortMoveGenerator(this);
    }

    /// <summary>Закрытый пункт непроходим (строгое правило проекта).</summary>
    public bool ClosedPointBlocksPassage => _closedPointBlocksPassage;

    /// <inheritdoc />
    public NardyVariant Variant => NardyVariant.Short;

    /// <inheritdoc />
    public IMoveGenerator MoveGenerator => _generator;

    /// <inheritdoc />
    public Board CreateInitialBoard()
    {
        var board = Board.CreateEmpty();
        foreach (var color in new[] { PlayerColor.White, PlayerColor.Black })
        {
            foreach (var (ownNumber, count) in StartLayout)
            {
                board = board.WithPoint(ToPoint(color, ownNumber), color, count);
            }
        }

        return board;
    }

    /// <inheritdoc />
    public IReadOnlyList<Move> GetStepMoves(Board board, PlayerColor player, int die)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(player);

        var moves = new List<Move>();
        if (die < Dice.MinValue || die > Dice.MaxValue)
        {
            return moves.AsReadOnly();
        }

        // Приоритет бара: пока на баре есть шашки, любые другие ходы запрещены.
        if (board.BarCount(player) > 0)
        {
            var entry = ToPoint(player, BarEntryBase - die);
            if (!board.IsClosedFor(entry, player))
            {
                moves.Add(Move.BarEntry(entry, die));
            }

            return moves.AsReadOnly();
        }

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
                if (IsPathOpen(board, player, own, destination))
                {
                    moves.Add(Move.Play(from, ToPoint(player, destination), die));
                }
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

    /// <summary>Собственный номер пункта для игрока (24 — самый дальний, 1 — последний перед домом).</summary>
    internal static int OwnNumber(PlayerColor player, Point point) =>
        ReferenceEquals(player, PlayerColor.White) ? point.Number : OwnPointCount + 1 - point.Number;

    /// <summary>Пункт по собственному номеру игрока.</summary>
    internal static Point ToPoint(PlayerColor player, int ownNumber) =>
        Point.FromNumber(ReferenceEquals(player, PlayerColor.White) ? ownNumber : OwnPointCount + 1 - ownNumber);

    /// <summary>
    /// Путь открыт, если ни один пункт между исходным (не включая) и пунктом назначения (включая) не закрыт соперником.
    /// Правило проекта (NARDY_RULES.md): закрытый пункт непроходим. Вся логика прохода сосредоточена здесь.
    /// </summary>
    private bool IsPathOpen(Board board, PlayerColor player, int ownFrom, int ownDestination)
    {
        // Без запрета прохода значим только пункт назначения: перепрыгивание разрешено.
        var firstChecked = _closedPointBlocksPassage ? ownFrom - 1 : ownDestination;
        for (var own = firstChecked; own >= ownDestination; own--)
        {
            if (board.IsClosedFor(ToPoint(player, own), player))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Все оставшиеся шашки в доме и на баре пусто — условие начала выбрасывания.</summary>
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

    /// <summary>Есть ли шашки игрока в доме дальше указанного пункта (выбрасывание «с большего» тогда запрещено).</summary>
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

        if (board.BarCount(player) > 0 && !move.IsBarEntry)
        {
            return "Сначала нужно ввести шашки с бара.";
        }

        if (move.IsBarEntry)
        {
            if (board.BarCount(player) == 0)
            {
                return "На баре нет шашек для ввода.";
            }

            var expected = ToPoint(player, BarEntryBase - move.Die);
            if (move.To != expected)
            {
                return $"Кубиком {move.Die} шашка вводится только на пункт {expected}.";
            }

            return $"Пункт {move.To} закрыт: на нём две или более шашки соперника.";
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
            return "Шашка выходит за пределы доски: выбрасывать можно только из дома, когда все шашки в доме.";
        }

        if (move.To != ToPoint(player, destination))
        {
            return "Ход не соответствует значению кубика.";
        }

        return board.IsClosedFor(move.To, player)
            ? $"Пункт {move.To} закрыт: на нём две или более шашки соперника."
            : "Путь закрыт: на пути стоит пункт с двумя или более шашками соперника.";
    }
}
