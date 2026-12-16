namespace Nardy.Tests;

/// <summary>
/// Матчи ИИ против ИИ на фиксированных seed (результат детерминирован). Правила — международный проход
/// <c>ShortRules(false)</c>: при строгом правиле партии между слабыми игроками могут зайти в вечную блокировку.
/// Пороги выбраны до запуска и обоснованы в docs/superpowers/plans/02-short-ai-heuristics.md §5.
/// </summary>
public sealed class MatchTests
{
    private const int Seed = 2026;
    private const int FastGames = 100;
    private const int FastThreshold = 55;
    private const int McstGames = 10;
    private const int MctsThreshold = 7;

    private static readonly ShortRules InternationalRules = new(closedPointBlocksPassage: false);

    /// <summary>Серия 20 кю против 30 кю считается один раз: два теста читают один и тот же детерминированный результат.</summary>
    private static readonly Lazy<SeriesResult> BeginnerVsNovice = new(() =>
        MatchRunner.PlaySeries(DifficultyLevel.Beginner, DifficultyLevel.Novice, FastGames, Seed, InternationalRules));

    [Fact]
    public void Двадцать_кю_выигрывает_у_тридцати_кю_не_менее_55_партий_из_100()
    {
        var result = BeginnerVsNovice.Value;
        Assert.True(result.StrongWins >= FastThreshold, $"Выиграно {result.StrongWins} из {FastGames}.");
    }

    [Fact]
    public void Все_сто_партий_двадцать_кю_против_тридцати_кю_доходят_до_конца()
    {
        Assert.Equal(0, BeginnerVsNovice.Value.Unfinished);
    }

    [Fact]
    public void Пятнадцать_кю_выигрывает_у_тридцати_кю_не_менее_7_партий_из_10()
    {
        var result = MatchRunner.PlaySeries(DifficultyLevel.Improver, DifficultyLevel.Novice, McstGames, Seed, InternationalRules);
        Assert.True(result.StrongWins >= MctsThreshold, $"Выиграно {result.StrongWins} из {McstGames}.");
    }

    [Fact]
    public void Серия_с_одним_seed_повторяется_побитно()
    {
        var first = MatchRunner.PlaySeries(DifficultyLevel.Beginner, DifficultyLevel.Novice, McstGames, Seed, InternationalRules);
        var second = MatchRunner.PlaySeries(DifficultyLevel.Beginner, DifficultyLevel.Novice, McstGames, Seed, InternationalRules);
        Assert.Equal(first, second);
    }

    /// <summary>
    /// Проверяет механику нейро-MCTS (поиск + оценщик), а не качество обученной сети: вместо сети подставлен
    /// <see cref="HeuristicEvaluator"/>. Порог 7 из 10 зафиксирован до запуска, как и для MCTS 15 кю.
    /// </summary>
    [Fact]
    public void Девять_кю_с_оценщиком_выигрывает_у_тридцати_кю_не_менее_7_партий_из_10()
    {
        var result = MatchRunner.PlaySeries(
            DifficultyLevel.Apprentice, DifficultyLevel.Novice, McstGames, Seed, InternationalRules, new HeuristicEvaluator());
        Assert.True(result.StrongWins >= MctsThreshold, $"Выиграно {result.StrongWins} из {McstGames}.");
    }

    [Fact]
    public void Все_партии_девяти_кю_против_тридцати_кю_доходят_до_конца()
    {
        var result = MatchRunner.PlaySeries(
            DifficultyLevel.Apprentice, DifficultyLevel.Novice, McstGames, Seed, InternationalRules, new HeuristicEvaluator());
        Assert.Equal(0, result.Unfinished);
    }
}
