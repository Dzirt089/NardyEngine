namespace Nardy.Bench;

/// <summary>Итог серии партий: победы A и B, неоконченные, рейтинги Elo до и после (K=32, старт 1500).</summary>
public sealed record SeriesOutcome(
    int WinsA,
    int WinsB,
    int Unfinished,
    double RatingAStart,
    double RatingAEnd,
    double RatingBStart,
    double RatingBEnd);

/// <summary>Проведение партий и серий между селекторами с фиксированными seed (как в MatchRunner тестов).</summary>
public static class MatchLab
{
    /// <summary>Лимит ходов на партию; при взаимной блокировке партия считается неоконченной.</summary>
    public const int MaxTurns = 4000;

    /// <summary>Разбор токена уровня для CLI: 30, 25, 20, 15, 10, 9, 5, 1d, 5d (и алиасы).</summary>
    public static DifficultyLevel ParseLevel(string token) => token.Trim().ToLowerInvariant() switch
    {
        "30" or "30k" or "novice" => DifficultyLevel.Novice,
        "25" or "25k" or "learner" => DifficultyLevel.Learner,
        "20" or "20k" or "beginner" => DifficultyLevel.Beginner,
        "15" or "15k" or "improver" => DifficultyLevel.Improver,
        "10" or "10k" or "intermediate" => DifficultyLevel.Intermediate,
        "9" or "9k" or "apprentice" => DifficultyLevel.Apprentice,
        "5" or "5k" or "advanced" => DifficultyLevel.Advanced,
        "1d" or "1dan" or "expert" => DifficultyLevel.Expert,
        "5d" or "5dan" or "master" => DifficultyLevel.Master,
        _ => throw new ArgumentException($"Неизвестный уровень: {token}."),
    };

    /// <summary>Краткое описание механизма уровня.</summary>
    public static string DescribeMechanism(DifficultyLevel level)
    {
        if (level.NeuralNetworkRequired)
        {
            return $"neural-mcts ({level.PlayoutBudget}, depth {level.SearchDepth})";
        }

        if (level.PlayoutBudget > 0)
        {
            return $"mcts ({level.PlayoutBudget})";
        }

        return level.RandomnessPercent >= DifficultyLevel.MaxRandomnessPercent
            ? "random (100%)"
            : $"mixed ({level.RandomnessPercent}% random)";
    }

    /// <summary>Создаёт селектор уровня; decayPercent &gt; 0 оборачивает его заменой доли ходов на случайные.</summary>
    public static IMoveSelector CreateSelector(DifficultyLevel level, IPositionEvaluator? evaluator, Random random, int decayPercent, IRules rules)
    {
        var baseSelector = AiFactory.Create(level, evaluator, random, rules);
        if (decayPercent <= 0)
        {
            return baseSelector;
        }

        var randomSelector = new RandomMoveSelector(rules, random);
        return new MixedMoveSelector(randomSelector, baseSelector, decayPercent, random);
    }

    /// <summary>Селектор эталонного соперника: heuristic0 (эвристика без случайности), random или уровень.</summary>
    public static IMoveSelector CreateReference(string reference, IPositionEvaluator? evaluator, Random random, IRules rules)
    {
        switch (reference.Trim().ToLowerInvariant())
        {
            case "heuristic0":
                return Equals(rules.Variant, NardyVariant.Short)
                    ? new HeuristicMoveSelector(rules, random)
                    : new LongHeuristicMoveSelector(rules, random);
            case "random":
                return new RandomMoveSelector(rules, random);
            default:
                return CreateSelector(ParseLevel(reference), evaluator, random, 0, rules);
        }
    }

    /// <summary>Играет одну партию; возвращает победителя или null при лимите ходов.</summary>
    public static PlayerColor? PlayGame(IMoveSelector white, IMoveSelector black, IRules rules, Random diceRandom)
    {
        var state = new GameState(rules, PlayerColor.White);
        for (var turn = 0; turn < MaxTurns && !state.Status.IsFinished; turn++)
        {
            var roll = state.Roll(diceRandom);
            if (roll.IsFailure)
            {
                throw new InvalidOperationException(roll.Error);
            }

            var selector = ReferenceEquals(state.CurrentPlayer, PlayerColor.White) ? white : black;
            while (state.Dice is not null)
            {
                var move = state.GetLegalMoves().Count == 0
                    ? Move.Pass()
                    : selector.SelectMove(state.Board, state.RemainingDice, state.CurrentPlayer);
                var result = state.ApplyMove(move);
                if (!result.IsSuccess)
                {
                    throw new InvalidOperationException(result.Error);
                }
            }
        }

        return state.Winner;
    }

    /// <summary>Серия партий между двумя уровнями с чередованием цветов и обновлением Elo (K=32).</summary>
    public static SeriesOutcome PlaySeries(
        DifficultyLevel levelA,
        DifficultyLevel levelB,
        int games,
        int seed,
        IRules rules,
        IPositionEvaluator? evaluator,
        int decayA = 0,
        int decayB = 0) =>
        PlaySeriesCustom(
            game => CreateSelector(levelA, evaluator, new Random(seed + game), decayA, rules),
            game => CreateSelector(levelB, evaluator, new Random(seed + 1000 + game), decayB, rules),
            games,
            seed,
            rules);

    /// <summary>Серия партий уровня против эталона при заданной доле случайных ходов.</summary>
    public static SeriesOutcome PlayAgainstReference(
        DifficultyLevel level,
        string reference,
        int decayPercent,
        int games,
        int seed,
        IRules rules,
        IPositionEvaluator? evaluator) =>
        PlaySeriesCustom(
            game => CreateSelector(level, evaluator, new Random(seed + game), decayPercent, rules),
            game => CreateReference(reference, evaluator, new Random(seed + 1000 + game), rules),
            games,
            seed,
            rules);

    /// <summary>Произвольная серия: фабрики селекторов A и B получают номер партии.</summary>
    public static SeriesOutcome PlaySeriesCustom(Func<int, IMoveSelector> makeA, Func<int, IMoveSelector> makeB, int games, int seed, IRules rules)
    {
        int winsA = 0, winsB = 0, unfinished = 0;
        var ratingA = EloCalculator.InitialRating;
        var ratingB = EloCalculator.InitialRating;
        var startA = ratingA;
        var startB = ratingB;

        for (var game = 0; game < games; game++)
        {
            var selectorA = makeA(game);
            var selectorB = makeB(game);
            var aIsWhite = game % 2 == 0;
            var winner = PlayGame(
                aIsWhite ? selectorA : selectorB,
                aIsWhite ? selectorB : selectorA,
                rules,
                new Random(seed + 2000 + game));

            if (winner is null)
            {
                unfinished++;
                continue;
            }

            var aWon = ReferenceEquals(winner, PlayerColor.White) == aIsWhite;
            var expectedA = EloCalculator.Expected(ratingA, ratingB, 1);
            var actualA = aWon ? 1.0 : 0.0;
            ratingA = EloCalculator.UpdateRating(ratingA, expectedA, actualA);
            ratingB = EloCalculator.UpdateRating(ratingB, 1.0 - expectedA, 1.0 - actualA);
            if (aWon)
            {
                winsA++;
            }
            else
            {
                winsB++;
            }
        }

        return new SeriesOutcome(winsA, winsB, unfinished, startA, ratingA, startB, ratingB);
    }
}
