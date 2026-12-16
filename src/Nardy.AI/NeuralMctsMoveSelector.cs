namespace Nardy.AI;

/// <summary>
/// MCTS с нейросетевой оценкой вместо случайного доигрывания партии. Корень — легальные шаги, бюджет делится
/// между ними по UCB1. Симуляция: шаг, добор своего хода случайными шагами, затем ещё (глубина − 1) ходов сторон
/// по очереди (случайные кубики, жадные шаги по оценке сети) и оценка листа сетью.
/// При глубине 1 и последнем оставшемся кубике шаги оцениваются сетью напрямую — симуляции не нужны.
/// Селектор знает только порт <see cref="IPositionEvaluator"/>, ONNX ему неизвестен (AGENTS_NARDY.md §5).
/// </summary>
public sealed class NeuralMctsMoveSelector : IMoveSelector
{
    private readonly IRules _rules;
    private readonly Random _random;
    private readonly int _playoutBudget;
    private readonly int _searchDepth;
    private readonly IPositionEvaluator _evaluator;

    /// <summary>Создаёт селектор.</summary>
    /// <param name="rules">Правила варианта.</param>
    /// <param name="random">Источник случайности: при фиксированном seed выбор детерминирован.</param>
    /// <param name="playoutBudget">Число симуляций на выбор шага; должно быть положительным.</param>
    /// <param name="searchDepth">Глубина поиска в ходах сторон (1 — только свой ход); должна быть положительной.</param>
    /// <param name="evaluator">Готовый оценщик позиции.</param>
    /// <exception cref="DomainException">Оценщик не готов (модель не загружена).</exception>
    public NeuralMctsMoveSelector(IRules rules, Random random, int playoutBudget, int searchDepth, IPositionEvaluator evaluator)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(evaluator);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(playoutBudget);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(searchDepth);
        if (!evaluator.IsReady)
        {
            throw new DomainException("Оценщик позиции не готов: модель не загружена.");
        }

        _rules = rules;
        _random = random;
        _playoutBudget = playoutBudget;
        _searchDepth = searchDepth;
        _evaluator = evaluator;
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

        if (moves.Count == 1)
        {
            return moves[0];
        }

        if (_searchDepth == 1 && remainingDice.Count == 1)
        {
            return BestByDirectEvaluation(board, moves, player);
        }

        var visits = new int[moves.Count];
        var totals = new float[moves.Count];
        for (var done = 0; done < _playoutBudget; done++)
        {
            var arm = done < moves.Count ? done : BanditStatistics.ChooseArm(visits, totals, done);
            totals[arm] += Simulate(board, moves[arm], remainingDice, player);
            visits[arm]++;
        }

        return moves[BanditStatistics.MostVisited(visits, totals)];
    }

    private Move BestByDirectEvaluation(Board board, IReadOnlyList<Move> moves, PlayerColor player)
    {
        var best = moves[0];
        var bestValue = float.NegativeInfinity;
        foreach (var move in moves)
        {
            var value = ValueAfter(board.ApplyMove(move, player), player);
            if (value > bestValue)
            {
                bestValue = value;
                best = move;
            }
        }

        return best;
    }

    /// <summary>Оценка позиции после хода игрока: победа — 1, иначе оценка сети.</summary>
    private float ValueAfter(Board after, PlayerColor player) =>
        _rules.HasWon(after, player) ? 1f : _evaluator.Evaluate(after, player);

    private float Simulate(Board root, Move first, IReadOnlyList<int> dice, PlayerColor rootPlayer)
    {
        var board = root.Clone();
        board.MakeMove(first, rootPlayer);
        if (_rules.HasWon(board, rootPlayer))
        {
            return 1f;
        }

        var remaining = new List<int>(dice);
        remaining.Remove(first.Die);
        if (PlayTurn(board, rootPlayer, remaining, greedy: false))
        {
            return 1f;
        }

        var mover = rootPlayer;
        for (var ply = 1; ply < _searchDepth; ply++)
        {
            mover = mover.Opponent();
            remaining = new List<int>(Dice.Roll(_random).Values());
            if (PlayTurn(board, mover, remaining, greedy: true))
            {
                return ReferenceEquals(mover, rootPlayer) ? 1f : 0f;
            }
        }

        var value = _evaluator.Evaluate(board, mover);
        return ReferenceEquals(mover, rootPlayer) ? value : 1f - value;
    }

    /// <summary>Доигрывает ход; <see langword="true"/>, если игрок выиграл.</summary>
    private bool PlayTurn(Board board, PlayerColor player, List<int> remaining, bool greedy)
    {
        while (remaining.Count > 0)
        {
            var moves = _rules.MoveGenerator.GenerateLegalMoves(board, player, remaining);
            if (moves.Count == 0)
            {
                board.MakeMove(Move.Pass(), player);
                return false;
            }

            var move = greedy ? BestByDirectEvaluation(board, moves, player) : moves[_random.Next(moves.Count)];
            board.MakeMove(move, player);
            remaining.Remove(move.Die);
            if (_rules.HasWon(board, player))
            {
                return true;
            }
        }

        return false;
    }
}
