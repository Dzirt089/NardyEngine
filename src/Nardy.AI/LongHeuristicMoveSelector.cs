namespace Nardy.AI;

/// <summary>
/// Жадный выбор шага для длинных нард: выигрывает шаг, после которого <see cref="LongHeuristicEvaluator"/> даёт
/// лучшую оценку. Среди равных шагов выбор случаен (из переданного <see cref="Random"/>).
/// </summary>
public sealed class LongHeuristicMoveSelector : IMoveSelector
{
    private readonly IRules _rules;
    private readonly Random _random;
    private readonly LongHeuristicEvaluator _evaluator = new();

    /// <summary>Создаёт селектор.</summary>
    /// <param name="rules">Правила длинных нард.</param>
    /// <param name="random">Источник случайности для выбора среди равных шагов.</param>
    public LongHeuristicMoveSelector(IRules rules, Random random)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(random);
        _rules = rules;
        _random = random;
    }

    /// <inheritdoc />
    public Move SelectMove(Board board, IReadOnlyList<int> remainingDice, PlayerColor player)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(remainingDice);
        ArgumentNullException.ThrowIfNull(player);

        var moves = _rules.MoveGenerator.GenerateLegalMoves(board, player, remainingDice);
        if (moves.Count == 0)
        {
            return Move.Pass();
        }

        var bestScore = float.NegativeInfinity;
        var best = new List<Move>();
        foreach (var move in moves)
        {
            var score = _evaluator.Evaluate(board.ApplyMove(move, player), player);
            if (score > bestScore)
            {
                bestScore = score;
                best.Clear();
                best.Add(move);
            }
            else if (score == bestScore)
            {
                best.Add(move);
            }
        }

        return best[_random.Next(best.Count)];
    }
}
