namespace Nardy.App.Services;

/// <summary>Цепочка шагов одной шашки до цели: один или несколько ходов подряд из генератора правил.</summary>
/// <param name="Steps">Шаги по порядку; каждый легален в позиции после предыдущего.</param>
public sealed record CompositeRoute(IReadOnlyList<Move> Steps)
{
    /// <summary>Цепочка кончается выходом в дом.</summary>
    public bool EndsHome => Steps[^1].IsBearOff;

    /// <summary>Номер конечного пункта 1..24 или <see cref="CompositeMoves.HomeTarget"/> для выхода в дом.</summary>
    public int TargetNumber => EndsHome ? CompositeMoves.HomeTarget : Steps[^1].To.Number;
}

/// <summary>
/// Ходы одной шашкой на сумму кубиков (спека 17, §3.2). Каждый шаг берётся из <see cref="IMoveGenerator"/> для текущей позиции
/// и оставшихся кубиков, поэтому цепочка равна последовательному <see cref="GameState.ApplyMove"/>: правила не меняются.
/// </summary>
public static class CompositeMoves
{
    /// <summary>Ключ цели «дом» вместо номера пункта.</summary>
    public const int HomeTarget = 0;

    /// <summary>Находит кратчайшую цепочку к каждой достижимой цели выбранной шашки.</summary>
    /// <param name="rules">Правила варианта.</param>
    /// <param name="board">Позиция.</param>
    /// <param name="player">Чей ход.</param>
    /// <param name="remainingDice">Неиспользованные кубики.</param>
    /// <param name="from">Пункт выбранной шашки или <see langword="null"/>, если выбран бар.</param>
    /// <returns>По одной цепочке на цель, в порядке нахождения (сначала короткие).</returns>
    public static IReadOnlyList<CompositeRoute> FindRoutes(IRules rules, Board board, PlayerColor player, IReadOnlyList<int> remainingDice, Point? from)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(remainingDice);

        var routes = new List<CompositeRoute>();
        var reached = new HashSet<int>();
        var queue = new Queue<SearchNode>();
        foreach (var move in rules.MoveGenerator.GenerateLegalMoves(board, player, remainingDice))
        {
            var fromMatches = from is null ? move.IsBarEntry : !move.IsBarEntry && move.From == from.Value;
            if (fromMatches)
            {
                queue.Enqueue(Advance(board, player, remainingDice, Array.Empty<Move>(), move));
            }
        }

        while (queue.Count > 0)
        {
            var node = queue.Dequeue();
            var route = new CompositeRoute(node.Steps);
            if (reached.Add(route.TargetNumber))
            {
                routes.Add(route);
            }

            var last = node.Steps[^1];
            if (last.IsBearOff || node.Remaining.Count == 0 || rules.HasWon(node.Board, player))
            {
                continue;
            }

            foreach (var move in rules.MoveGenerator.GenerateLegalMoves(node.Board, player, node.Remaining))
            {
                if (!move.IsBarEntry && move.From == last.To)
                {
                    queue.Enqueue(Advance(node.Board, player, node.Remaining, node.Steps, move));
                }
            }
        }

        return routes.AsReadOnly();
    }

    private static SearchNode Advance(Board board, PlayerColor player, IReadOnlyList<int> remaining, IReadOnlyList<Move> steps, Move move)
    {
        var left = remaining.ToList();
        left.Remove(move.Die);
        var path = steps.Append(move).ToList().AsReadOnly();
        return new SearchNode(board.ApplyMove(move, player), left.AsReadOnly(), path);
    }

    private sealed record SearchNode(Board Board, IReadOnlyList<int> Remaining, IReadOnlyList<Move> Steps);
}
