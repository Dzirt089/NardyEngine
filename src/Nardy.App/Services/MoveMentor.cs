using Nardy.AI;

namespace Nardy.App.Services;

/// <summary>Вариант хода целиком: шаги, итоговая позиция и её оценка для ходившего.</summary>
/// <param name="Moves">Шаги хода по порядку.</param>
/// <param name="Result">Позиция после хода.</param>
/// <param name="Score">Оценка позиции для ходившего: больше — лучше.</param>
public sealed record TurnOption(IReadOnlyList<Move> Moves, Board Result, float Score);

/// <summary>Оценка сыгранного хода наставником (спека 18, §2.2).</summary>
/// <param name="Title">Название оценки для экрана.</param>
/// <param name="IsMistake">Промах: попадает в журнал наставника.</param>
public sealed record MoveGrade(string Title, bool IsMistake)
{
    /// <summary>Лучший или почти лучший ход.</summary>
    public static MoveGrade Excellent { get; } = new("Отлично", false);

    /// <summary>Небольшая потеря.</summary>
    public static MoveGrade Good { get; } = new("Хорошо", false);

    /// <summary>Заметная потеря.</summary>
    public static MoveGrade Inaccuracy { get; } = new("Неточность", true);

    /// <summary>Большая потеря.</summary>
    public static MoveGrade Mistake { get; } = new("Ошибка", true);

    /// <summary>Выбора не было: один вариант хода.</summary>
    public static MoveGrade Forced { get; } = new("Вынужденный ход", false);
}

/// <summary>Разбор сыгранного хода.</summary>
/// <param name="Grade">Оценка.</param>
/// <param name="Best">Лучший вариант хода.</param>
/// <param name="LossShare">Доля потери от 0 (лучший) до 1 (худший вариант).</param>
public sealed record TurnReview(MoveGrade Grade, TurnOption Best, float LossShare);

/// <summary>Наставник: перебирает варианты хода и сравнивает итоговые позиции оценщиком (спека 18).</summary>
public static class MoveMentor
{
    /// <summary>Доля потери, до которой ход «Отлично».</summary>
    public const float ExcellentLossShare = 0.02f;

    /// <summary>Доля потери, до которой ход «Хорошо».</summary>
    public const float GoodLossShare = 0.15f;

    /// <summary>Доля потери, до которой ход «Неточность»; дальше — «Ошибка».</summary>
    public const float InaccuracyLossShare = 0.4f;

    private const float ScoreEpsilon = 1e-6f;

    /// <summary>Все различные по итоговой позиции варианты оставшейся части хода.</summary>
    /// <param name="rules">Правила варианта.</param>
    /// <param name="board">Позиция перед ходом.</param>
    /// <param name="player">Кто ходит.</param>
    /// <param name="dice">Неиспользованные кубики.</param>
    /// <param name="evaluator">Оценщик итоговых позиций.</param>
    /// <param name="cancellationToken">Токен отмены фонового перебора.</param>
    /// <returns>Варианты с оценками; пусто, если ходов нет.</returns>
    public static IReadOnlyList<TurnOption> EnumerateTurns(
        IRules rules,
        Board board,
        PlayerColor player,
        IReadOnlyList<int> dice,
        IPositionEvaluator evaluator,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(dice);
        ArgumentNullException.ThrowIfNull(evaluator);
        cancellationToken.ThrowIfCancellationRequested();

        var finals = new Dictionary<Board, IReadOnlyList<Move>>();
        var seen = new HashSet<(Board Board, string Dice)>();
        var pending = new Stack<SearchNode>();
        pending.Push(new SearchNode(board, dice.ToList().AsReadOnly(), Array.Empty<Move>()));
        while (pending.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var node = pending.Pop();
            if (!seen.Add((node.Board, DiceKey(node.Remaining))))
            {
                continue;
            }

            var steps = node.Remaining.Count == 0 || rules.HasWon(node.Board, player)
                ? new List<Move>()
                : rules.MoveGenerator.GenerateLegalMoves(node.Board, player, node.Remaining).Where(move => !move.IsPass).ToList();
            if (steps.Count == 0)
            {
                finals.TryAdd(node.Board, node.Moves);
                continue;
            }

            foreach (var move in steps)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var left = node.Remaining.ToList();
                left.Remove(move.Die);
                pending.Push(new SearchNode(node.Board.ApplyMove(move, player), left.AsReadOnly(), node.Moves.Append(move).ToList().AsReadOnly()));
            }
        }

        cancellationToken.ThrowIfCancellationRequested();

        return finals
            .Where(pair => pair.Value.Count > 0)
            .Select(pair => new TurnOption(pair.Value, pair.Key, evaluator.Evaluate(pair.Key, player)))
            .ToList()
            .AsReadOnly();
    }

    /// <summary>Вариант с наибольшей оценкой.</summary>
    /// <param name="options">Варианты хода.</param>
    /// <returns>Лучший вариант или <see langword="null"/>, если вариантов нет.</returns>
    public static TurnOption? BestTurn(IReadOnlyList<TurnOption> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return options.Count == 0 ? null : options.MaxBy(option => option.Score);
    }

    /// <summary>Разбирает сыгранный ход: сравнивает итог с лучшим и худшим вариантом.</summary>
    /// <param name="rules">Правила варианта.</param>
    /// <param name="start">Позиция в начале хода.</param>
    /// <param name="player">Кто ходил.</param>
    /// <param name="dice">Кубики хода.</param>
    /// <param name="played">Позиция после сыгранного хода.</param>
    /// <param name="evaluator">Оценщик позиций.</param>
    /// <returns>Разбор или <see langword="null"/>, если у хода не было вариантов.</returns>
    public static TurnReview? Review(
        IRules rules,
        Board start,
        PlayerColor player,
        IReadOnlyList<int> dice,
        Board played,
        IPositionEvaluator evaluator)
    {
        ArgumentNullException.ThrowIfNull(played);
        var options = EnumerateTurns(rules, start, player, dice, evaluator);
        var best = BestTurn(options);
        if (best is null)
        {
            return null;
        }

        if (options.Count == 1)
        {
            return new TurnReview(MoveGrade.Forced, best, 0f);
        }

        var worst = options.Min(option => option.Score);
        var spread = best.Score - worst;
        var loss = Math.Max(0f, best.Score - evaluator.Evaluate(played, player));
        var share = spread <= ScoreEpsilon ? 0f : Math.Min(1f, loss / spread);
        return new TurnReview(Grade(share), best, share);
    }

    /// <summary>Оценка по доле потери.</summary>
    /// <param name="lossShare">Доля потери от 0 до 1.</param>
    /// <returns>Оценка хода.</returns>
    public static MoveGrade Grade(float lossShare) =>
        lossShare <= ExcellentLossShare ? MoveGrade.Excellent
        : lossShare <= GoodLossShare ? MoveGrade.Good
        : lossShare <= InaccuracyLossShare ? MoveGrade.Inaccuracy
        : MoveGrade.Mistake;

    private static string DiceKey(IReadOnlyList<int> dice) => string.Join(',', dice.OrderBy(value => value));

    private sealed record SearchNode(Board Board, IReadOnlyList<int> Remaining, IReadOnlyList<Move> Moves);
}

/// <summary>Оценщик для наставника: нейросеть варианта, если загружена, иначе эвристика Nardy.AI (спека 18, §2.4).</summary>
public static class MentorEvaluator
{
    /// <summary>Самый сильный доступный оценщик позиции.</summary>
    /// <param name="variant">Вариант нард.</param>
    /// <param name="evaluators">Оценщики по вариантам.</param>
    /// <returns>Готовый оценщик.</returns>
    public static IPositionEvaluator For(NardyVariant variant, IEvaluatorProvider evaluators)
    {
        ArgumentNullException.ThrowIfNull(variant);
        ArgumentNullException.ThrowIfNull(evaluators);
        if (evaluators.GetEvaluator(variant) is { IsReady: true } neural)
        {
            return neural;
        }

        return variant == NardyVariant.Long ? new LongHeuristicEvaluator() : new HeuristicEvaluator();
    }
}
