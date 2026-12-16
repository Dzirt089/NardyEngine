namespace Nardy.AI.Onnx;

/// <summary>
/// Кодирует позицию в 198 входов в духе TD-Gammon 0.0 с точки зрения ходящего игрока
/// (docs/superpowers/specs/03-onnx-contract.md, §2). Нумерация пунктов — «своя» у каждой стороны:
/// пункт 1 — ближайший к собственному дому.
/// </summary>
public static class PositionEncoder
{
    /// <summary>Длина входного вектора.</summary>
    public const int InputSize = 198;

    private const int UnitsPerPoint = 4;
    private const int PointsBlock = Point.Count * UnitsPerPoint;
    private const int MoverBarIndex = 2 * PointsBlock;
    private const int OpponentBarIndex = MoverBarIndex + 1;
    private const int MoverOffIndex = MoverBarIndex + 2;
    private const int OpponentOffIndex = MoverBarIndex + 3;
    private const int MoverTurnIndex = MoverBarIndex + 4;
    private const int OpponentTurnIndex = MoverBarIndex + 5;
    private const int UnitsThreshold = 3;
    private const float UnitsDivisor = 2f;

    /// <summary>Кодирует позицию.</summary>
    /// <param name="board">Позиция.</param>
    /// <param name="mover">Игрок, чей ход (кодируется как «свой»).</param>
    /// <returns>Вектор из <see cref="InputSize"/> чисел.</returns>
    public static float[] Encode(Board board, PlayerColor mover)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(mover);

        var opponent = mover.Opponent();
        var input = new float[InputSize];
        for (var number = 1; number <= Point.Count; number++)
        {
            var point = Point.FromNumber(number);
            WriteUnits(input, UnitsPerPoint * (OwnNumber(mover, number) - 1), board.GetCheckers(point, mover));
            WriteUnits(input, PointsBlock + (UnitsPerPoint * (OwnNumber(opponent, number) - 1)), board.GetCheckers(point, opponent));
        }

        input[MoverBarIndex] = board.BarCount(mover) / UnitsDivisor;
        input[OpponentBarIndex] = board.BarCount(opponent) / UnitsDivisor;
        input[MoverOffIndex] = board.HomeCount(mover) / (float)Board.CheckersPerPlayer;
        input[OpponentOffIndex] = board.HomeCount(opponent) / (float)Board.CheckersPerPlayer;
        input[MoverTurnIndex] = 1f;
        input[OpponentTurnIndex] = 0f;
        return input;
    }

    private static int OwnNumber(PlayerColor color, int number) =>
        ReferenceEquals(color, PlayerColor.White) ? number : Point.Count + 1 - number;

    private static void WriteUnits(float[] input, int offset, int count)
    {
        if (count < 1)
        {
            return;
        }

        input[offset] = 1f;
        input[offset + 1] = count >= 2 ? 1f : 0f;
        input[offset + 2] = count >= UnitsThreshold ? 1f : 0f;
        input[offset + 3] = count > UnitsThreshold ? (count - UnitsThreshold) / UnitsDivisor : 0f;
    }
}
