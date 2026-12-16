namespace Nardy.AI;

/// <summary>
/// Эвристическая оценка позиции без обучения: гонка (pip count), бар, закрытые пункты, блоты под ударом
/// и выброшенные шашки. Взвешенная сумма разностей «игрок − противник» переводится в вероятность логистической функцией.
/// </summary>
public sealed class HeuristicEvaluator : IPositionEvaluator
{
    // Веса подобраны из соотношения: проигрыш одной шашки на бару примерно равен отставанию в 20 пипов.
    private const float PipWeight = 0.03f;
    private const float BarWeight = 0.6f;
    private const float ClosedPointWeight = 0.15f;
    private const float BlotWeight = 0.25f;
    private const float BorneOffWeight = 0.1f;

    /// <inheritdoc />
    public bool IsReady => true;

    /// <inheritdoc />
    public float Evaluate(Board board, PlayerColor player)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(player);

        var opponent = player.Opponent();
        if (board.HomeCount(player) == Board.CheckersPerPlayer)
        {
            return 1f;
        }

        if (board.HomeCount(opponent) == Board.CheckersPerPlayer)
        {
            return 0f;
        }

        var score =
            (BoardMetrics.PipCount(board, opponent) - BoardMetrics.PipCount(board, player)) * PipWeight
            + (board.BarCount(opponent) - board.BarCount(player)) * BarWeight
            + (BoardMetrics.ClosedPoints(board, player) - BoardMetrics.ClosedPoints(board, opponent)) * ClosedPointWeight
            + (BoardMetrics.ExposedBlots(board, opponent) - BoardMetrics.ExposedBlots(board, player)) * BlotWeight
            + (board.HomeCount(player) - board.HomeCount(opponent)) * BorneOffWeight;

        return 1f / (1f + MathF.Exp(-score));
    }
}
