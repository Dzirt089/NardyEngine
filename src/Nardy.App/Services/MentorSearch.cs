using Nardy.AI;

namespace Nardy.App.Services;

/// <summary>
/// Поиск лучшего хода для Наставника: при загруженной нейромодели — нейросетевой MCTS, иначе прежний
/// перебор вариантов с эвристической оценкой. Вычисление синхронное и может быть отменено токеном.
/// </summary>
public static class MentorSearch
{
    /// <summary>Бюджет оценок сети за один шаг Наставника в коротких нардах (профиль Master).</summary>
    public const int ShortSearchBudget = 800;

    /// <summary>Глубина поиска Наставника в коротких нардах.</summary>
    public const int ShortSearchDepth = 2;

    /// <summary>Сколько лучших конечных позиций своего хода углублять в коротких нардах.</summary>
    public const int ShortDeepEndpointLimit = 2;

    /// <summary>Бюджет оценок сети за один шаг Наставника в длинных нардах (профиль Master).</summary>
    public const int LongSearchBudget = 8000;

    /// <summary>Глубина поиска Наставника в длинных нардах.</summary>
    public const int LongSearchDepth = 2;

    /// <summary>Сколько лучших конечных позиций своего хода углублять в длинных нардах.</summary>
    public const int LongDeepEndpointLimit = 8;

    /// <summary>Сколько исходов броска соперника учитывать при глубоком поиске.</summary>
    public const int OpponentRollLimit = 21;

    /// <summary>Есть ли для варианта готовая нейросетевая оценка — условие нейросетевого поиска.</summary>
    /// <param name="variant">Вариант нард.</param>
    /// <param name="evaluators">Оценщики по вариантам.</param>
    /// <returns><see langword="true"/>, если нейросеть загружена.</returns>
    public static bool HasNeuralModel(NardyVariant variant, IEvaluatorProvider evaluators)
    {
        ArgumentNullException.ThrowIfNull(variant);
        ArgumentNullException.ThrowIfNull(evaluators);
        return evaluators.GetEvaluator(variant) is { IsReady: true };
    }

    /// <summary>Находит лучший ход Наставника с учётом оставшихся кубиков.</summary>
    /// <param name="rules">Правила варианта.</param>
    /// <param name="board">Позиция перед ходом.</param>
    /// <param name="player">Кто ходит.</param>
    /// <param name="dice">Неиспользованные кубики.</param>
    /// <param name="evaluators">Оценщики по вариантам.</param>
    /// <param name="random">Источник случайности; при фиксированном seed поиск детерминирован.</param>
    /// <param name="cancellationToken">Токен отмены фонового расчёта.</param>
    /// <returns>Шаги лучшего хода; пусто, если ходов нет.</returns>
    public static IReadOnlyList<Move> BestTurn(
        IRules rules,
        Board board,
        PlayerColor player,
        IReadOnlyList<int> dice,
        IEvaluatorProvider evaluators,
        Random random,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(dice);
        ArgumentNullException.ThrowIfNull(evaluators);
        ArgumentNullException.ThrowIfNull(random);

        cancellationToken.ThrowIfCancellationRequested();
        if (evaluators.GetEvaluator(rules.Variant) is { IsReady: true } neural)
        {
            return BestTurnWithNeuralSearch(rules, board, player, dice, neural, random, cancellationToken);
        }

        var evaluator = MentorEvaluator.For(rules.Variant, evaluators);
        var options = MoveMentor.EnumerateTurns(rules, board, player, dice, evaluator, cancellationToken);
        return MoveMentor.BestTurn(options)?.Moves ?? Array.Empty<Move>();
    }

    private static IReadOnlyList<Move> BestTurnWithNeuralSearch(
        IRules rules,
        Board board,
        PlayerColor player,
        IReadOnlyList<int> dice,
        IPositionEvaluator evaluator,
        Random random,
        CancellationToken cancellationToken)
    {
        var isLong = Equals(rules.Variant, NardyVariant.Long);
        var selector = new NeuralMctsMoveSelector(
            rules,
            random,
            isLong ? LongSearchBudget : ShortSearchBudget,
            isLong ? LongSearchDepth : ShortSearchDepth,
            evaluator,
            searchWidth: 0,
            searchTemperature: 0f,
            randomMovePercent: 0,
            deepEndpointLimit: isLong ? LongDeepEndpointLimit : ShortDeepEndpointLimit,
            opponentRollLimit: OpponentRollLimit);

        var moves = new List<Move>();
        var remaining = dice.ToList();
        var current = board;
        while (remaining.Count > 0 && !rules.HasWon(current, player))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var legal = rules.MoveGenerator.GenerateLegalMoves(current, player, remaining);
            if (legal.Count == 0 || legal.All(move => move.IsPass))
            {
                break;
            }

            var move = selector.SelectMove(current, remaining.AsReadOnly(), player, cancellationToken);
            if (move.IsPass || !legal.Contains(move))
            {
                move = legal.First(candidate => !candidate.IsPass);
            }

            moves.Add(move);
            current = current.ApplyMove(move, player);
            remaining.Remove(move.Die);
        }

        return moves.AsReadOnly();
    }
}
