namespace Nardy.AI;

/// <summary>Создаёт селектор ходов под вариант и уровень сложности (D-002, D-006, D-007).</summary>
public static class AiFactory
{
    /// <summary>Набор AI-компонентов варианта: правила, эвристический шаг и MCTS. Вариант выбирается по таблице, без ветвлений по варианту.</summary>
    private sealed record VariantKit(
        Func<IRules> CreateRules,
        Func<IRules, Random, IMoveSelector> CreateHeuristic,
        Func<IRules, Random, int, IMoveSelector> CreateMcts);

    private static readonly Dictionary<NardyVariant, VariantKit> Kits = new()
    {
        [NardyVariant.Short] = new VariantKit(
            () => new ShortRules(),
            (rules, random) => new HeuristicMoveSelector(rules, random),
            (rules, random, budget) => new MctsMoveSelector(rules, random, budget)),
        [NardyVariant.Long] = new VariantKit(
            () => new LongRules(),
            (rules, random) => new LongHeuristicMoveSelector(rules, random),
            (rules, random, budget) => new LongMctsMoveSelector(rules, random, budget)),
    };

    /// <summary>Создаёт селектор для варианта нард со стандартными правилами этого варианта.</summary>
    /// <param name="variant">Вариант нард.</param>
    /// <param name="level">Уровень сложности.</param>
    /// <param name="evaluator">Оценщик позиции этого варианта; нужен только уровням с <see cref="DifficultyLevel.NeuralNetworkRequired"/>, остальные его игнорируют.</param>
    /// <param name="random">Источник случайности; при фиксированном seed игра ИИ детерминирована.</param>
    /// <returns>Селектор ходов.</returns>
    /// <exception cref="DomainException">Вариант неизвестен либо уровень требует нейросеть, а оценщика нет или модель не загружена (D-007: без молчаливого отката на эвристику).</exception>
    public static IMoveSelector Create(NardyVariant variant, DifficultyLevel level, IPositionEvaluator? evaluator, Random random)
    {
        ArgumentNullException.ThrowIfNull(variant);
        return Build(FindKit(variant), null, level, evaluator, random);
    }

    /// <summary>Создаёт селектор для заданных правил; вариант определяется по <see cref="IRules.Variant"/>.</summary>
    /// <param name="level">Уровень сложности.</param>
    /// <param name="evaluator">Оценщик позиции; нужен только уровням с <see cref="DifficultyLevel.NeuralNetworkRequired"/>, остальные его игнорируют.</param>
    /// <param name="random">Источник случайности; при фиксированном seed игра ИИ детерминирована.</param>
    /// <param name="rules">Правила варианта; по умолчанию короткие нарды со строгим правилом прохода.</param>
    /// <returns>Селектор ходов.</returns>
    /// <exception cref="DomainException">Уровень требует нейросеть, а оценщика нет или модель не загружена.</exception>
    public static IMoveSelector Create(DifficultyLevel level, IPositionEvaluator? evaluator, Random random, IRules? rules = null)
    {
        var activeRules = rules ?? new ShortRules();
        return Build(FindKit(activeRules.Variant), activeRules, level, evaluator, random);
    }

    private static VariantKit FindKit(NardyVariant variant) =>
        Kits.TryGetValue(variant, out var kit)
            ? kit
            : throw new DomainException($"Для варианта нард «{variant.Name}» нет набора AI.");

    private static IMoveSelector Build(VariantKit kit, IRules? rules, DifficultyLevel level, IPositionEvaluator? evaluator, Random random)
    {
        ArgumentNullException.ThrowIfNull(level);
        ArgumentNullException.ThrowIfNull(random);
        var activeRules = rules ?? kit.CreateRules();

        if (level.NeuralNetworkRequired)
        {
            if (evaluator is null || !evaluator.IsReady)
            {
                throw new DomainException(
                    $"Уровень {level.RankLabel} требует нейросетевую оценку позиции для варианта «{activeRules.Variant.Name}», но модель не загружена.");
            }

            var profile = ResolveNeuralProfile(activeRules.Variant, level);
            return new NeuralMctsMoveSelector(
                activeRules,
                random,
                profile.Budget,
                profile.Depth,
                evaluator,
                profile.Width,
                profile.Temperature,
                profile.RandomMovePercent,
                profile.DeepEndpointLimit,
                profile.OpponentRollLimit);
        }

        if (level.PlayoutBudget > 0)
        {
            return kit.CreateMcts(activeRules, random, level.PlayoutBudget);
        }

        var randomSelector = new RandomMoveSelector(activeRules, random);
        if (level.RandomnessPercent >= DifficultyLevel.MaxRandomnessPercent)
        {
            return randomSelector;
        }

        return new MixedMoveSelector(randomSelector, kit.CreateHeuristic(activeRules, random), level.RandomnessPercent, random);
    }

    /// <summary>
    /// Параметры нейропоиска с учётом варианта: для коротких нард берутся значения уровня,
    /// для длинных — отдельный профиль, откалиброванный по матчам (слабее сеть, нужна своя градация).
    /// </summary>
    private static NeuralSearchProfile ResolveNeuralProfile(NardyVariant variant, DifficultyLevel level)
    {
        if (!Equals(variant, NardyVariant.Long))
        {
            return new NeuralSearchProfile(level.PlayoutBudget, level.SearchDepth, level.SearchWidth, 0f, 0, 2, 21);
        }

        if (ReferenceEquals(level, DifficultyLevel.Apprentice))
        {
            return new NeuralSearchProfile(800, 2, 0, 0f, 0, 2, 4);
        }

        if (ReferenceEquals(level, DifficultyLevel.Advanced))
        {
            return new NeuralSearchProfile(1200, 2, 0, 0f, 0, 4, 4);
        }

        if (ReferenceEquals(level, DifficultyLevel.Expert))
        {
            return new NeuralSearchProfile(2000, 2, 0, 0f, 0, 8, 4);
        }

        return ReferenceEquals(level, DifficultyLevel.Master)
            ? new NeuralSearchProfile(8000, 2, 0, 0f, 0, 8, 21)
            : new NeuralSearchProfile(level.PlayoutBudget, level.SearchDepth, level.SearchWidth, 0f, 0, 2, 21);
    }

    private sealed record NeuralSearchProfile(
        int Budget,
        int Depth,
        int Width,
        float Temperature,
        int RandomMovePercent,
        int DeepEndpointLimit,
        int OpponentRollLimit);
}
