namespace Nardy.AI;

/// <summary>
/// Выбирает шаг по приоритетам: взять блот противника, закрыть пункт, не оставить блот под ударом,
/// продвинуть шашку в дом. Среди равных по оценке шагов выбор случаен (из переданного <see cref="Random"/>).
/// </summary>
public sealed class HeuristicMoveSelector : IMoveSelector
{
    // Порядок величин задаёт приоритеты: взятие > закрытие пункта > штраф за блот > дом > продвижение.
    private const float CaptureScore = 100f;
    private const float MakePointScore = 50f;
    private const float BlotPenalty = 40f;
    private const float BearOffScore = 20f;
    private const float HomeEntryScore = 10f;
    private const float RearAdvanceWeight = 0.1f;

    private readonly IRules _rules;
    private readonly Random _random;

    /// <summary>Создаёт селектор.</summary>
    /// <param name="rules">Правила варианта.</param>
    /// <param name="random">Источник случайности для выбора среди равных шагов.</param>
    public HeuristicMoveSelector(IRules rules, Random random)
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
            var score = Score(board, board.ApplyMove(move, player), move, player);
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

    private static float Score(Board before, Board after, Move move, PlayerColor player)
    {
        var score = 0f;
        if (after.BarCount(player.Opponent()) > before.BarCount(player.Opponent()))
        {
            score += CaptureScore;
        }

        if (!move.IsBearOff && before.GetCheckers(move.To, player) == 1)
        {
            score += MakePointScore;
        }

        score -= BlotPenalty * BoardMetrics.ExposedBlots(after, player);

        if (move.IsBearOff)
        {
            return score + BearOffScore;
        }

        if (!move.IsBarEntry)
        {
            var from = BoardMetrics.OwnNumber(player, move.From);
            var to = BoardMetrics.OwnNumber(player, move.To);
            if (from > BoardMetrics.HomeSize && to <= BoardMetrics.HomeSize)
            {
                score += HomeEntryScore;
            }

            // Тянем дальние шашки вперёд: они дольше всего остаются под угрозой.
            score += from * RearAdvanceWeight;
        }

        return score;
    }
}
