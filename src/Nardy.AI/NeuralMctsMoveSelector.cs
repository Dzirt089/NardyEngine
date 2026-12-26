namespace Nardy.AI;

/// <summary>
/// Детерминированный нейропоиск выбора хода: полный перебор своего хода (или ограниченной ширины/глубины)
/// с оценкой листьев только через <see cref="IPositionEvaluator"/>; эвристика как запасной вариант запрещена.
/// Корень — легальные первые шаги; при глубине 1 перебираются все оптимальные продолжения своего хода,
/// при глубине больше 1 — ожидание ответа соперника по всем 21 исходам броска и его лучший ход, затем лист.
/// Бюджет — максимальное число вызовов сети за один выбор шага (backend.md §7: без времени).
/// Случайность используется только для выбора между равными по оценке ходами через переданный <see cref="Random"/>.
/// Селектор знает только порт <see cref="IPositionEvaluator"/>, ONNX ему неизвестен (AGENTS_NARDY.md §5).
/// </summary>
public sealed class NeuralMctsMoveSelector : IMoveSelector
{
    /// <summary>Допуск равенства оценок при случайном выборе среди лучших ходов.</summary>
    private const float TieTolerance = 1e-6f;

    /// <summary>Предохранитель числа уникальных конечных позиций полного хода (защита от взрыва дублей).</summary>
    private const int MaxTurnEndpoints = 4096;

    /// <summary>Все 21 различные пары кубиков с весами вероятности (дубль — 1, не дубль — 2 из 36).</summary>
    private static readonly DiceOutcome[] Outcomes = CreateOutcomes();

    /// <summary>Порядок обхода исходов броска шагом 8 по модулю 21 (взаимно прост с 21): префиксы равномерны.</summary>
    private static readonly int[] OutcomeOrder = CreateOutcomeOrder();

    private readonly IRules _rules;
    private readonly Random _random;
    private readonly int _playoutBudget;
    private readonly int _searchDepth;
    private readonly int _searchWidth;
    private readonly float _searchTemperature;
    private readonly int _randomMovePercent;
    private readonly int _deepEndpointLimit;
    private readonly int _opponentRollLimit;
    private readonly IPositionEvaluator _evaluator;

    /// <summary>Создаёт селектор.</summary>
    /// <param name="rules">Правила варианта.</param>
    /// <param name="random">Источник случайности: при фиксированном seed выбор детерминирован.</param>
    /// <param name="playoutBudget">Максимальное число оценок сети за один выбор шага; должно быть положительным.</param>
    /// <param name="searchDepth">Глубина поиска в ходах сторон (1 — только свой ход, 2 — с ответом соперника); должна быть положительной.</param>
    /// <param name="evaluator">Готовый оценщик позиции.</param>
    /// <param name="searchWidth">Сколько первых ходов-кандидатов (по быстрой оценке после шага) рассматривать полно; 0 — все.</param>
    /// <param name="searchTemperature">Температура выбора среди оценённых сетью ходов: 0 — строго лучший, больше — мягче выбор.</param>
    /// <param name="randomMovePercent">Доля ходов, выбранных равновероятно среди легальных, 0..100; калибровочное ослабление уровня.</param>
    /// <param name="deepEndpointLimit">Сколько лучших конечных позиций своего хода получают глубокую оценку при глубине больше 1.</param>
    /// <param name="opponentRollLimit">Сколько исходов броска соперника учитывать при глубине больше 1; 21 — все.</param>
    /// <exception cref="DomainException">Оценщик не готов (модель не загружена).</exception>
    public NeuralMctsMoveSelector(
        IRules rules,
        Random random,
        int playoutBudget,
        int searchDepth,
        IPositionEvaluator evaluator,
        int searchWidth = 0,
        float searchTemperature = 0f,
        int randomMovePercent = 0,
        int deepEndpointLimit = 2,
        int opponentRollLimit = 21)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(evaluator);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(playoutBudget);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(searchDepth);
        ArgumentOutOfRangeException.ThrowIfNegative(searchWidth);
        ArgumentOutOfRangeException.ThrowIfNegative(searchTemperature);
        ArgumentOutOfRangeException.ThrowIfNegative(randomMovePercent);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(randomMovePercent, DifficultyLevel.MaxRandomnessPercent);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(deepEndpointLimit);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(opponentRollLimit);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(opponentRollLimit, Outcomes.Length);
        if (!evaluator.IsReady)
        {
            throw new DomainException("Оценщик позиции не готов: модель не загружена.");
        }

        _rules = rules;
        _random = random;
        _playoutBudget = playoutBudget;
        _searchDepth = searchDepth;
        _searchWidth = searchWidth;
        _searchTemperature = searchTemperature;
        _randomMovePercent = randomMovePercent;
        _deepEndpointLimit = deepEndpointLimit;
        _opponentRollLimit = opponentRollLimit;
        _evaluator = evaluator;
    }

    /// <inheritdoc />
    public Move SelectMove(Board board, IReadOnlyList<int> remainingDice, PlayerColor player) =>
        SelectMove(board, remainingDice, player, CancellationToken.None);

    /// <inheritdoc />
    public Move SelectMove(Board board, IReadOnlyList<int> remainingDice, PlayerColor player, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(remainingDice);
        ArgumentNullException.ThrowIfNull(player);
        cancellationToken.ThrowIfCancellationRequested();

        var moves = _rules.MoveGenerator.GenerateLegalMoves(board, player, remainingDice);
        if (moves.Count == 0)
        {
            return Move.Pass();
        }

        if (moves.Count == 1)
        {
            return moves[0];
        }

        if (_randomMovePercent > 0
            && _random.Next(DifficultyLevel.MaxRandomnessPercent) < _randomMovePercent)
        {
            return moves[_random.Next(moves.Count)];
        }

        var context = new SearchContext(_playoutBudget, cancellationToken);
        var candidates = OrderRootMoves(board, moves, player, context);
        if (candidates.Count == 0)
        {
            return moves[0];
        }

        var allowed = _searchWidth > 0 && candidates.Count > _searchWidth
            ? candidates.Take(_searchWidth).ToList()
            : candidates;
        if (_searchDepth == 1 && allowed.Count == 1 && _searchTemperature <= 0f)
        {
            return allowed[0].Move;
        }

        var endpoints = CollectRootEndpoints(board, remainingDice, player, allowed, context);
        if (endpoints.Count == 0)
        {
            return allowed[0].Move;
        }

        if (_searchDepth == 1)
        {
            return SelectByImmediateValue(endpoints, player, context);
        }

        return SelectByDeepValue(endpoints, player, context);
    }

    /// <summary>Ранжирует первые ходы по быстрой оценке позиции сразу после шага; при нехватке бюджета сохраняет исходный порядок.</summary>
    private List<RootCandidate> OrderRootMoves(Board board, IReadOnlyList<Move> moves, PlayerColor player, SearchContext context)
    {
        var scored = new List<RootCandidate>(moves.Count);
        for (var index = 0; index < moves.Count; index++)
        {
            context.ThrowIfCancellationRequested();
            var move = moves[index];
            var after = board.ApplyMove(move, player);
            float value;
            if (_rules.HasWon(after, player))
            {
                value = 1f;
            }
            else if (context.TryEvaluate(after, player, _evaluator, out var immediate))
            {
                value = immediate;
            }
            else
            {
                value = float.NegativeInfinity;
            }

            scored.Add(new RootCandidate(move, value, index));
        }

        return scored
            .OrderByDescending(candidate => candidate.Immediate)
            .ThenBy(candidate => candidate.Order)
            .ToList();
    }

    /// <summary>Собирает уникальные конечные позиции полного хода для допустимых первых шагов с привязкой к первому шагу.</summary>
    private List<TurnEndpoint> CollectRootEndpoints(
        Board board,
        IReadOnlyList<int> remainingDice,
        PlayerColor player,
        IReadOnlyList<RootCandidate> allowed,
        SearchContext context)
    {
        var endpoints = new List<TurnEndpoint>();
        var seen = new HashSet<Board>();
        foreach (var candidate in allowed)
        {
            context.ThrowIfCancellationRequested();
            var after = board.ApplyMove(candidate.Move, player);
            if (_rules.HasWon(after, player))
            {
                AddEndpoint(endpoints, seen, after, candidate.Move);
                continue;
            }

            var remaining = RemoveOne(remainingDice, candidate.Move.Die);
            if (remaining.Count == 0)
            {
                AddEndpoint(endpoints, seen, after, candidate.Move);
                continue;
            }

            var nextMoves = _rules.MoveGenerator.GenerateLegalMoves(after, player, remaining);
            if (nextMoves.Count == 0)
            {
                AddEndpoint(endpoints, seen, after, candidate.Move);
                continue;
            }

            foreach (var end in EnumerateTurnEnds(after, remaining, player, context))
            {
                AddEndpoint(endpoints, seen, end, candidate.Move);
            }
        }

        return endpoints;
    }

    /// <summary>Выбирает первый шаг по лучшей непосредственной оценке конечной позиции хода (глубина 1).</summary>
    private Move SelectByImmediateValue(List<TurnEndpoint> endpoints, PlayerColor player, SearchContext context)
    {
        var scored = new List<MoveScore>(endpoints.Count);
        foreach (var endpoint in endpoints)
        {
            context.ThrowIfCancellationRequested();
            if (!context.TryEvaluateForPlayer(endpoint.Board, player, _rules, _evaluator, out var value))
            {
                break;
            }

            scored.Add(new MoveScore(endpoint.FirstMove, value));
        }

        return ChooseMove(scored, endpoints[0].FirstMove);
    }

    /// <summary>Выбирает первый шаг по лучшей глубокой оценке конечных позиций хода (глубина 2 и больше).</summary>
    private Move SelectByDeepValue(List<TurnEndpoint> endpoints, PlayerColor player, SearchContext context)
    {
        var ranked = new List<TurnEndpoint>(endpoints.Count);
        foreach (var endpoint in endpoints)
        {
            context.ThrowIfCancellationRequested();
            var value = context.TryEvaluateForPlayer(endpoint.Board, player, _rules, _evaluator, out var immediate)
                ? immediate
                : float.NegativeInfinity;
            ranked.Add(endpoint with { Immediate = value });
        }

        var selected = ranked
            .OrderByDescending(endpoint => endpoint.Immediate)
            .ThenBy(endpoint => endpoint.Order)
            .Take(_deepEndpointLimit)
            .ToList();
        var completeMoves = new List<MoveScore>(selected.Count);
        var partialMoves = new List<MoveScore>(selected.Count);
        foreach (var endpoint in selected)
        {
            context.ThrowIfCancellationRequested();
            var result = AfterTurnValue(endpoint.Board, player, _searchDepth, context);
            if (float.IsNaN(result.Value))
            {
                continue;
            }

            if (result.Complete)
            {
                completeMoves.Add(new MoveScore(endpoint.FirstMove, result.Value));
            }
            else
            {
                partialMoves.Add(new MoveScore(endpoint.FirstMove, result.Value));
            }
        }

        if (completeMoves.Count > 0)
        {
            return ChooseMove(completeMoves, selected[0].FirstMove);
        }

        if (partialMoves.Count > 0)
        {
            return ChooseMove(partialMoves, selected[0].FirstMove);
        }

        return selected.Count > 0 ? selected[0].FirstMove : endpoints[0].FirstMove;
    }

    /// <summary>
    /// Выбор среди ходов: при нулевой температуре — случайный из лучших в пределах допуска,
    /// при положительной — выбор по мягкому максимуму от оценок сети (все кандидаты уже оценены сетью).
    /// </summary>
    private Move ChooseMove(List<MoveScore> candidates, Move fallback)
    {
        if (candidates.Count == 0)
        {
            return fallback;
        }

        var distinct = new List<MoveScore>();
        foreach (var candidate in candidates)
        {
            var index = distinct.FindIndex(item => item.Move == candidate.Move);
            if (index < 0)
            {
                distinct.Add(candidate);
            }
            else if (candidate.Value > distinct[index].Value)
            {
                distinct[index] = candidate;
            }
        }

        if (_searchTemperature <= 0f)
        {
            var bestValue = float.NegativeInfinity;
            var bestMoves = new List<Move>();
            foreach (var candidate in distinct)
            {
                if (candidate.Value > bestValue + TieTolerance)
                {
                    bestValue = candidate.Value;
                    bestMoves.Clear();
                    bestMoves.Add(candidate.Move);
                }
                else if (candidate.Value >= bestValue - TieTolerance)
                {
                    bestMoves.Add(candidate.Move);
                }
            }

            return bestMoves[_random.Next(bestMoves.Count)];
        }

        var maxValue = distinct.Max(candidate => candidate.Value);
        var weights = new double[distinct.Count];
        var total = 0.0;
        for (var index = 0; index < distinct.Count; index++)
        {
            var weight = Math.Exp((distinct[index].Value - maxValue) / _searchTemperature);
            weights[index] = weight;
            total += weight;
        }

        var roll = _random.NextDouble() * total;
        var accumulated = 0.0;
        for (var index = 0; index < distinct.Count; index++)
        {
            accumulated += weights[index];
            if (roll <= accumulated)
            {
                return distinct[index].Move;
            }
        }

        return distinct[^1].Move;
    }

    /// <summary>Все уникальные позиции, которыми может закончиться оптимальный по числу кубиков ход игрока.</summary>
    private IReadOnlyList<Board> EnumerateTurnEnds(Board board, IReadOnlyList<int> dice, PlayerColor player, SearchContext context)
    {
        context.ThrowIfCancellationRequested();
        var key = new TurnKey(board, EncodeDice(dice), player.Id);
        if (context.TurnMemo.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var moves = _rules.MoveGenerator.GenerateLegalMoves(board, player, dice);
        if (moves.Count == 0)
        {
            var single = new[] { board };
            context.TurnMemo[key] = single;
            return single;
        }

        var ends = new List<Board>();
        var seen = new HashSet<Board>();
        foreach (var move in moves)
        {
            context.ThrowIfCancellationRequested();
            var after = board.ApplyMove(move, player);
            if (_rules.HasWon(after, player))
            {
                AddBoard(ends, seen, after);
                continue;
            }

            if (ends.Count >= MaxTurnEndpoints)
            {
                break;
            }

            var remaining = RemoveOne(dice, move.Die);
            if (remaining.Count == 0)
            {
                AddBoard(ends, seen, after);
                continue;
            }

            var nextMoves = _rules.MoveGenerator.GenerateLegalMoves(after, player, remaining);
            if (nextMoves.Count == 0)
            {
                AddBoard(ends, seen, after);
                continue;
            }

            foreach (var end in EnumerateTurnEnds(after, remaining, player, context))
            {
                context.ThrowIfCancellationRequested();
                if (ends.Count >= MaxTurnEndpoints)
                {
                    break;
                }

                AddBoard(ends, seen, end);
            }
        }

        context.TurnMemo[key] = ends;
        return ends;
    }

    /// <summary>Оценка позиции после завершённого хода <paramref name="mover"/> с учётом оставшейся глубины.</summary>
    private SearchValue AfterTurnValue(Board board, PlayerColor mover, int turnsAhead, SearchContext context)
    {
        context.ThrowIfCancellationRequested();
        if (_rules.HasWon(board, mover))
        {
            return SearchValue.FromValue(1f);
        }

        if (_rules.HasWon(board, mover.Opponent()))
        {
            return SearchValue.FromValue(0f);
        }

        if (turnsAhead <= 1)
        {
            return context.TryEvaluate(board, mover, _evaluator, out var leaf)
                ? SearchValue.FromValue(leaf)
                : SearchValue.Unknown;
        }

        var opponent = ExpectTurn(board, mover.Opponent(), turnsAhead - 1, context);
        return float.IsNaN(opponent.Value)
            ? SearchValue.Unknown
            : new SearchValue(1f - opponent.Value, opponent.Complete);
    }

    /// <summary>Лучшая оценка хода игрока с заданными кубиками; при глубине больше 1 — через ожидание ответа соперника.</summary>
    private SearchValue EvaluateTurnValue(
        Board board,
        IReadOnlyList<int> dice,
        PlayerColor player,
        int turnsAhead,
        SearchContext context)
    {
        context.ThrowIfCancellationRequested();
        var ends = EnumerateTurnEnds(board, dice, player, context);
        if (ends.Count == 0)
        {
            return AfterTurnValue(board, player, turnsAhead, context);
        }

        if (turnsAhead <= 1)
        {
            var best = float.NegativeInfinity;
            var complete = true;
            foreach (var end in ends)
            {
                context.ThrowIfCancellationRequested();
                if (!context.TryEvaluateForPlayer(end, player, _rules, _evaluator, out var value))
                {
                    complete = false;
                    break;
                }

                if (value > best)
                {
                    best = value;
                }
            }

            return float.IsNegativeInfinity(best) ? SearchValue.Unknown : new SearchValue(best, complete);
        }

        var scored = new List<(Board End, float Immediate, int Order)>(ends.Count);
        for (var index = 0; index < ends.Count; index++)
        {
            context.ThrowIfCancellationRequested();
            var end = ends[index];
            var value = context.TryEvaluateForPlayer(end, player, _rules, _evaluator, out var immediate)
                ? immediate
                : float.NegativeInfinity;
            scored.Add((end, value, index));
        }

        var selected = scored
            .OrderByDescending(item => item.Immediate)
            .ThenBy(item => item.Order)
            .Take(_deepEndpointLimit)
            .ToList();
        var bestDeep = float.NegativeInfinity;
        var allComplete = true;
        foreach (var item in selected)
        {
            context.ThrowIfCancellationRequested();
            var deep = AfterTurnValue(item.End, player, turnsAhead, context);
            if (!deep.Complete)
            {
                allComplete = false;
            }

            if (!float.IsNaN(deep.Value) && deep.Value > bestDeep)
            {
                bestDeep = deep.Value;
            }
        }

        return float.IsNegativeInfinity(bestDeep)
            ? SearchValue.Unknown
            : new SearchValue(bestDeep, allComplete);
    }

    /// <summary>Ожидаемая оценка хода соперника по исходам броска (вес дубля 1/36, иного броска 2/36; при лимите — нормировка).</summary>
    private SearchValue ExpectTurn(Board board, PlayerColor player, int turnsAhead, SearchContext context)
    {
        double weighted = 0;
        var totalWeight = 0;
        var complete = true;
        var selectedCount = Math.Min(_opponentRollLimit, Outcomes.Length);
        for (var index = 0; index < selectedCount; index++)
        {
            context.ThrowIfCancellationRequested();
            var outcome = Outcomes[OutcomeOrder[index]];
            var value = EvaluateTurnValue(board, outcome.Values, player, turnsAhead, context);
            if (!value.Complete)
            {
                complete = false;
            }

            if (float.IsNaN(value.Value))
            {
                continue;
            }

            weighted += outcome.Weight * value.Value;
            totalWeight += outcome.Weight;
        }

        if (totalWeight == 0)
        {
            return SearchValue.Unknown;
        }

        var isFullSet = selectedCount == Outcomes.Length;
        return new SearchValue((float)(weighted / totalWeight), complete && (!isFullSet || totalWeight == 36));
    }

    private static void AddEndpoint(List<TurnEndpoint> endpoints, HashSet<Board> seen, Board board, Move firstMove)
    {
        if (seen.Add(board))
        {
            endpoints.Add(new TurnEndpoint(board, firstMove, endpoints.Count));
        }
    }

    private static void AddBoard(List<Board> boards, HashSet<Board> seen, Board board)
    {
        if (seen.Add(board))
        {
            boards.Add(board);
        }
    }

    private static List<int> RemoveOne(IReadOnlyList<int> dice, int die)
    {
        var remaining = new List<int>(dice.Count);
        var removed = false;
        foreach (var value in dice)
        {
            if (!removed && value == die)
            {
                removed = true;
                continue;
            }

            remaining.Add(value);
        }

        return remaining;
    }

    private static long EncodeDice(IReadOnlyList<int> dice)
    {
        var sorted = dice.ToArray();
        Array.Sort(sorted);
        long key = sorted.Length;
        foreach (var die in sorted)
        {
            key = (key * 7) + die;
        }

        return key;
    }

    private static DiceOutcome[] CreateOutcomes()
    {
        var outcomes = new List<DiceOutcome>(21);
        for (var first = Dice.MinValue; first <= Dice.MaxValue; first++)
        {
            for (var second = first; second <= Dice.MaxValue; second++)
            {
                var values = Dice.Of(first, second).Values().ToArray();
                outcomes.Add(new DiceOutcome(values, first == second ? 1 : 2));
            }
        }

        return outcomes.ToArray();
    }

    private static int[] CreateOutcomeOrder()
    {
        var order = new int[Outcomes.Length];
        var current = 0;
        for (var index = 0; index < order.Length; index++)
        {
            order[index] = current;
            current = (current + 8) % order.Length;
        }

        return order;
    }

    private readonly record struct DiceOutcome(int[] Values, int Weight);

    private readonly record struct RootCandidate(Move Move, float Immediate, int Order);

    private readonly record struct MoveScore(Move Move, float Value);

    private readonly record struct TurnEndpoint(Board Board, Move FirstMove, int Order, float Immediate = 0f);

    private readonly record struct EvalKey(Board Board, int PlayerId);

    private readonly record struct TurnKey(Board Board, long DiceCode, int PlayerId);

    private readonly record struct SearchValue(float Value, bool Complete)
    {
        public static SearchValue Unknown => new(float.NaN, false);

        public static SearchValue FromValue(float value) => new(value, true);
    }

    private sealed class SearchContext
    {
        private readonly Dictionary<EvalKey, float> _evaluations = new();
        private int _remaining;

        public SearchContext(int evaluationBudget, CancellationToken cancellationToken)
        {
            _remaining = evaluationBudget;
            CancellationToken = cancellationToken;
        }

        public CancellationToken CancellationToken { get; }

        public Dictionary<TurnKey, IReadOnlyList<Board>> TurnMemo { get; } = new();

        public void ThrowIfCancellationRequested() => CancellationToken.ThrowIfCancellationRequested();

        public bool TryEvaluate(Board board, PlayerColor player, IPositionEvaluator evaluator, out float value)
        {
            ThrowIfCancellationRequested();
            var key = new EvalKey(board, player.Id);
            if (_evaluations.TryGetValue(key, out value))
            {
                return true;
            }

            if (_remaining <= 0)
            {
                value = float.NaN;
                return false;
            }

            _remaining--;
            value = evaluator.Evaluate(board, player);
            _evaluations[key] = value;
            return true;
        }

        public bool TryEvaluateForPlayer(
            Board board,
            PlayerColor player,
            IRules rules,
            IPositionEvaluator evaluator,
            out float value)
        {
            ThrowIfCancellationRequested();
            if (rules.HasWon(board, player))
            {
                value = 1f;
                return true;
            }

            if (rules.HasWon(board, player.Opponent()))
            {
                value = 0f;
                return true;
            }

            return TryEvaluate(board, player, evaluator, out value);
        }
    }
}
