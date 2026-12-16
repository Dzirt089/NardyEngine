namespace Nardy.AI;

/// <summary>
/// Эвристическая оценка позиции длинных нард: продвижение (pip count), шашки на голове, запертые шашки,
/// длина стены из занятых пунктов и выброшенные шашки. Взвешенная сумма разностей «игрок − соперник»
/// переводится в вероятность логистической функцией. Нейросетевой оценки для длинных нард пока нет (D-007).
/// </summary>
public sealed class LongHeuristicEvaluator : IPositionEvaluator
{
    // Вес пипа мал: на старте сумма расстояний около 360, а одна запертая шашка уже заметна.
    private const float PipWeight = 0.02f;
    private const float HeadWeight = 0.08f;
    private const float LockedWeight = 0.3f;
    private const float WallWeight = 0.1f;
    private const float HomeWeight = 0.1f;

    /// <summary>Стена длиннее этой длины не поощряется: шесть подряд строить нельзя, и она всё равно упирается в запрет.</summary>
    private const int MaxRewardedWall = LongRules.BlockLength - 1;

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
            (LongMetrics.PipCount(board, opponent) - LongMetrics.PipCount(board, player)) * PipWeight
            + (LongMetrics.HeadCheckers(board, opponent) - LongMetrics.HeadCheckers(board, player)) * HeadWeight
            + (LongMetrics.LockedCheckers(board, opponent) - LongMetrics.LockedCheckers(board, player)) * LockedWeight
            + (Wall(board, player) - Wall(board, opponent)) * WallWeight
            + (board.HomeCount(player) - board.HomeCount(opponent)) * HomeWeight;

        return 1f / (1f + MathF.Exp(-score));
    }

    private static int Wall(Board board, PlayerColor player) =>
        Math.Min(LongMetrics.LongestWall(board, player), MaxRewardedWall);
}
