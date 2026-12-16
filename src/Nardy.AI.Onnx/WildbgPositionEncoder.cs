namespace Nardy.AI.Onnx;

/// <summary>
/// Кодирует позицию во входы нейросетей wildbg (docs/superpowers/specs/06-wildbg-contract.md, §2, §3, §6, §9).
/// Все векторы строятся с точки зрения ходящего: его шашки идут от пункта 24 к пункту 1 (собственная нумерация Core),
/// «пункт i» wildbg — это пункт с собственным номером ходящего i, а шашки соперника на том же пункте лежат в том же
/// индексе. Один пункт занимает 4 числа (кодировка TD из спецификации, §3.1).
/// </summary>
public static class WildbgPositionEncoder
{
    /// <summary>Длина входа сети контактных позиций (и единой сети v0008).</summary>
    public const int ContactInputSize = 202;

    /// <summary>Длина входа сети гоночных позиций.</summary>
    public const int RaceInputSize = 186;

    private const int ValuesPerPoint = 4;
    private const int MoverOffIndex = 0;
    private const int OpponentOffIndex = 1;
    private const int MoverBarIndex = 2;
    private const int ContactMoverPointsIndex = MoverBarIndex + ValuesPerPoint;
    private const int ContactOpponentIndex = ContactMoverPointsIndex + (Point.Count * ValuesPerPoint);
    private const int RaceMoverPointsIndex = 2;
    private const int RaceMoverPointCount = Point.Count - 1;
    private const int RaceOpponentFirstPoint = 2;
    private const int RaceOpponentIndex = RaceMoverPointsIndex + (RaceMoverPointCount * ValuesPerPoint);
    private const int BarIndex = Point.Count + 1;
    private const int OpponentBarIndex = 0;
    private const int OneChecker = 1;
    private const int TwoCheckers = 2;
    private const int ThreeCheckers = 3;
    private const int NoChecker = -1;

    /// <summary>Кодирует позицию для сети контактных позиций (202 входа).</summary>
    /// <param name="board">Позиция.</param>
    /// <param name="mover">Игрок, чей ход в позиции (кодируется как «x» wildbg).</param>
    /// <returns>Вектор из <see cref="ContactInputSize"/> чисел.</returns>
    public static float[] EncodeContact(Board board, PlayerColor mover)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(mover);

        var opponent = mover.Opponent();
        var input = new float[ContactInputSize];
        input[MoverOffIndex] = board.HomeCount(mover);
        input[OpponentOffIndex] = board.HomeCount(opponent);
        WriteUnits(input, MoverBarIndex, board.BarCount(mover));
        WriteUnits(input, ContactOpponentIndex, board.BarCount(opponent));
        for (var index = 1; index <= Point.Count; index++)
        {
            var point = PointAt(mover, index);
            WriteUnits(input, ContactMoverPointsIndex + (ValuesPerPoint * (index - 1)), board.GetCheckers(point, mover));
            WriteUnits(input, ContactOpponentIndex + (ValuesPerPoint * index), board.GetCheckers(point, opponent));
        }

        return input;
    }

    /// <summary>Кодирует позицию для сети гоночных позиций (186 входов; бара и крайних пунктов нет).</summary>
    /// <param name="board">Позиция.</param>
    /// <param name="mover">Игрок, чей ход в позиции.</param>
    /// <returns>Вектор из <see cref="RaceInputSize"/> чисел.</returns>
    public static float[] EncodeRace(Board board, PlayerColor mover)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(mover);

        var opponent = mover.Opponent();
        var input = new float[RaceInputSize];
        input[MoverOffIndex] = board.HomeCount(mover);
        input[OpponentOffIndex] = board.HomeCount(opponent);
        for (var index = 1; index <= RaceMoverPointCount; index++)
        {
            WriteUnits(input, RaceMoverPointsIndex + (ValuesPerPoint * (index - 1)), board.GetCheckers(PointAt(mover, index), mover));
        }

        for (var index = RaceOpponentFirstPoint; index <= Point.Count; index++)
        {
            var offset = RaceOpponentIndex + (ValuesPerPoint * (index - RaceOpponentFirstPoint));
            WriteUnits(input, offset, board.GetCheckers(PointAt(mover, index), opponent));
        }

        return input;
    }

    /// <summary>
    /// Гонка ли это (контакта нет). По wildbg <c>game_phase</c> (position.rs): контакт, если самая дальняя шашка ходящего
    /// (бар считается дальше всех) лежит дальше самой ближней шашки соперника (бар соперника — ближе всех).
    /// Если у одной из сторон на доске нет шашек (все выброшены), контакта нет.
    /// </summary>
    /// <param name="board">Позиция.</param>
    /// <param name="mover">Игрок, чей ход в позиции.</param>
    /// <returns><see langword="true"/> — гонка.</returns>
    public static bool IsRace(Board board, PlayerColor mover)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(mover);

        var opponent = mover.Opponent();
        var lastOwn = BarIndex;
        if (board.BarCount(mover) == 0)
        {
            lastOwn = NoChecker;
            for (var index = Point.Count; index >= 1 && lastOwn == NoChecker; index--)
            {
                lastOwn = board.GetCheckers(PointAt(mover, index), mover) > 0 ? index : NoChecker;
            }
        }

        var firstOpponent = OpponentBarIndex;
        if (board.BarCount(opponent) == 0)
        {
            firstOpponent = NoChecker;
            for (var index = 1; index <= Point.Count && firstOpponent == NoChecker; index++)
            {
                firstOpponent = board.GetCheckers(PointAt(mover, index), opponent) > 0 ? index : NoChecker;
            }
        }

        return lastOwn == NoChecker || firstOpponent == NoChecker || lastOwn <= firstOpponent;
    }

    /// <summary>Пункт доски по индексу wildbg (собственному номеру ходящего).</summary>
    private static Point PointAt(PlayerColor mover, int index) =>
        Point.FromNumber(ReferenceEquals(mover, PlayerColor.White) ? index : Point.Count + 1 - index);

    /// <summary>Кодировка TD одного пункта: 0 — нули; 1 — 1000; 2 — 0100; 3 и больше — 001 и (n − 3) без деления.</summary>
    private static void WriteUnits(float[] input, int offset, int count)
    {
        switch (count)
        {
            case < OneChecker:
                return;
            case OneChecker:
                input[offset] = 1f;
                return;
            case TwoCheckers:
                input[offset + 1] = 1f;
                return;
            default:
                input[offset + TwoCheckers] = 1f;
                input[offset + ThreeCheckers] = count - ThreeCheckers;
                return;
        }
    }
}
