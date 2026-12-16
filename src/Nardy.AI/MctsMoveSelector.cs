namespace Nardy.AI;

/// <summary>
/// Монте-Карло выбор шага: корень — легальные шаги, бюджет делится между ними по UCB1, каждый playout доигрывает
/// партию случайными шагами. Дерево одноуровневое: после каждого шага следует бросок кубиков (узел случайности),
/// глубокое дерево по шагам не имеет смысла. Playout обрезается по <see cref="MaxPlayoutTurns"/> ходам и оценивается
/// оценщиком позиции — это защищает от бесконечных партий при взаимной блокировке пунктов.
/// Бюджет задаётся числом playout-ов, а не временем (backend.md §7).
/// </summary>
public sealed class MctsMoveSelector : IMoveSelector
{
    /// <summary>Глубина playout-а в ходах обеих сторон, после которой позиция оценивается оценщиком.</summary>
    public const int MaxPlayoutTurns = 24;

    private readonly IRules _rules;
    private readonly Random _random;
    private readonly int _playoutBudget;
    private readonly IPositionEvaluator _leafEvaluator;

    /// <summary>Создаёт селектор.</summary>
    /// <param name="rules">Правила варианта.</param>
    /// <param name="random">Источник случайности: при фиксированном seed выбор детерминирован.</param>
    /// <param name="playoutBudget">Число playout-ов на выбор шага; должно быть положительным.</param>
    /// <param name="leafEvaluator">Оценщик обрезанных playout-ов; по умолчанию <see cref="HeuristicEvaluator"/>.</param>
    public MctsMoveSelector(IRules rules, Random random, int playoutBudget, IPositionEvaluator? leafEvaluator = null)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(random);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(playoutBudget);
        _rules = rules;
        _random = random;
        _playoutBudget = playoutBudget;
        _leafEvaluator = leafEvaluator ?? new HeuristicEvaluator();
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

        var visits = new int[moves.Count];
        var totals = new float[moves.Count];
        for (var done = 0; done < _playoutBudget; done++)
        {
            var arm = done < moves.Count ? done : BanditStatistics.ChooseArm(visits, totals, done);
            totals[arm] += Playout(board, moves[arm], remainingDice, player);
            visits[arm]++;
        }

        return moves[BanditStatistics.MostVisited(visits, totals)];
    }

    private float Playout(Board root, Move first, IReadOnlyList<int> dice, PlayerColor rootPlayer)
    {
        var board = root.Clone();
        board.MakeMove(first, rootPlayer);
        if (_rules.HasWon(board, rootPlayer))
        {
            return 1f;
        }

        var current = rootPlayer;
        var remaining = new List<int>(dice);
        remaining.Remove(first.Die);

        for (var turn = 0; turn < MaxPlayoutTurns; turn++)
        {
            if (PlayRandomTurn(board, current, remaining))
            {
                return ReferenceEquals(current, rootPlayer) ? 1f : 0f;
            }

            current = current.Opponent();
            remaining = new List<int>(Dice.Roll(_random).Values());
        }

        return _leafEvaluator.Evaluate(board, rootPlayer);
    }

    /// <summary>Доигрывает ход случайными шагами; <see langword="true"/>, если игрок выиграл.</summary>
    private bool PlayRandomTurn(Board board, PlayerColor player, List<int> remaining)
    {
        while (remaining.Count > 0)
        {
            var moves = _rules.MoveGenerator.GenerateLegalMoves(board, player, remaining);
            if (moves.Count == 0)
            {
                // Пропуск записывается на доску: он завершает очередь соперника (служебные счётчики длинных нард).
                board.MakeMove(Move.Pass(), player);
                return false;
            }

            var move = moves[_random.Next(moves.Count)];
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
