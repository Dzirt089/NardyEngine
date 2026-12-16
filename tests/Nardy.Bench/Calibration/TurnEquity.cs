using System.Text;

namespace Nardy.Bench;

/// <summary>Результат анализа ходов: лучший первый шаг и оценка каждого легального первого шага.</summary>
public sealed record TurnAnalysis(Move BestMove, float BestEquity, IReadOnlyList<(Move Move, float Equity)> FirstMoves);

/// <summary>
/// Оценка полного хода игрока по оценщику позиции: первый шаг + оптимальное доигрывание оставшихся кубиков.
/// Итоговая equity — вероятность победы игрока (0..1) после завершения хода.
/// </summary>
public static class TurnEquity
{
    /// <summary>Анализирует все легальные первые шаги позиции с заданными кубиками.</summary>
    public static TurnAnalysis Analyze(Board board, IReadOnlyList<int> dice, PlayerColor player, IRules rules, IPositionEvaluator evaluator)
    {
        var memo = new Dictionary<string, float>(StringComparer.Ordinal);
        var legal = rules.MoveGenerator.GenerateLegalMoves(board, player, dice);
        if (legal.Count == 0)
        {
            var passEquity = evaluator.Evaluate(board, player);
            return new TurnAnalysis(Move.Pass(), passEquity, [(Move.Pass(), passEquity)]);
        }

        var all = new List<(Move Move, float Equity)>(legal.Count);
        var bestMove = legal[0];
        var bestEquity = float.NegativeInfinity;
        foreach (var move in legal)
        {
            var equity = EquityAfterFirst(board, move, dice, player, rules, evaluator, memo);
            all.Add((move, equity));
            if (equity > bestEquity)
            {
                bestEquity = equity;
                bestMove = move;
            }
        }

        return new TurnAnalysis(bestMove, bestEquity, all);
    }

    /// <summary>Equity первого шага при оптимальном доигрывании оставшихся кубиков.</summary>
    public static float EquityAfterFirst(Board board, Move first, IReadOnlyList<int> dice, PlayerColor player, IRules rules, IPositionEvaluator evaluator, Dictionary<string, float> memo)
    {
        var after = board.ApplyMove(first, player);
        if (rules.HasWon(after, player))
        {
            return 1f;
        }

        var remaining = RemoveOne(dice, first.Die);
        return remaining.Count == 0 ? evaluator.Evaluate(after, player) : BestContinuation(after, remaining, player, rules, evaluator, memo);
    }

    private static float BestContinuation(Board board, IReadOnlyList<int> dice, PlayerColor player, IRules rules, IPositionEvaluator evaluator, Dictionary<string, float> memo)
    {
        if (dice.Count == 0)
        {
            return evaluator.Evaluate(board, player);
        }

        var key = StateKey(board, dice, player);
        if (memo.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var moves = rules.MoveGenerator.GenerateLegalMoves(board, player, dice);
        float best;
        if (moves.Count == 0)
        {
            best = evaluator.Evaluate(board, player);
        }
        else
        {
            best = float.NegativeInfinity;
            foreach (var move in moves)
            {
                var after = board.ApplyMove(move, player);
                float value;
                if (rules.HasWon(after, player))
                {
                    value = 1f;
                }
                else
                {
                    var remaining = RemoveOne(dice, move.Die);
                    value = remaining.Count == 0 ? evaluator.Evaluate(after, player) : BestContinuation(after, remaining, player, rules, evaluator, memo);
                }

                if (value > best)
                {
                    best = value;
                }
            }
        }

        memo[key] = best;
        return best;
    }

    private static List<int> RemoveOne(IReadOnlyList<int> dice, int die)
    {
        var result = new List<int>(dice.Count);
        var removed = false;
        foreach (var value in dice)
        {
            if (!removed && value == die)
            {
                removed = true;
                continue;
            }

            result.Add(value);
        }

        return result;
    }

    private static string StateKey(Board board, IReadOnlyList<int> dice, PlayerColor player)
    {
        var builder = new StringBuilder(96);
        for (var i = 1; i <= 24; i++)
        {
            var point = Point.FromNumber(i);
            builder.Append(board.GetCheckers(point, PlayerColor.White)).Append(':').Append(board.GetCheckers(point, PlayerColor.Black)).Append(',');
        }

        builder.Append('|').Append(board.BarCount(PlayerColor.White)).Append(':').Append(board.BarCount(PlayerColor.Black))
            .Append('|').Append(board.HomeCount(PlayerColor.White)).Append(':').Append(board.HomeCount(PlayerColor.Black))
            .Append('|').Append(player.Name).Append('|');
        var sorted = dice.ToArray();
        Array.Sort(sorted);
        for (var i = 0; i < sorted.Length; i++)
        {
            builder.Append(sorted[i]).Append(',');
        }

        return builder.ToString();
    }
}
