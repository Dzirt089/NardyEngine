using Xunit.Abstractions;

namespace Nardy.Tests;

/// <summary>Долгая диагностика (несколько минут): выполняется только при переменной окружения NARDY_STRENGTH=1 и наличии моделей.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class WildbgStrengthFactAttribute : FactAttribute
{
    /// <summary>Создаёт атрибут для набора файлов.</summary>
    /// <param name="set">Нужный набор моделей.</param>
    public WildbgStrengthFactAttribute(WildbgSet set)
    {
        if (!WildbgModels.IsAvailable(set))
        {
            Skip = "Модели wildbg не найдены (models/README.md).";
        }
        else if (Environment.GetEnvironmentVariable("NARDY_STRENGTH") != "1")
        {
            Skip = "Долгая диагностика силы: задайте NARDY_STRENGTH=1.";
        }
    }
}

/// <summary>
/// Диагностика силы сети wildbg: одинаковый поиск (<see cref="NeuralMctsMoveSelector"/>, тот же бюджет и глубина), но у одной стороны
/// оценщик — сеть, у другой — <see cref="HeuristicEvaluator"/>. Так сравнивается именно оценка позиции, а не поиск.
/// Утверждение о силе здесь нарочно не делается (честная запись результата, а не подгонка порога): тест проверяет только
/// то, что все партии закончены, а числа выводит в отчёт. Итог серий записан в docs/superpowers/plans/06c-wildbg-strength.md.
/// Запуск: переменная окружения NARDY_STRENGTH=1 (иначе тесты пропускаются: серии идут около трёх минут).
/// Правила — международные (<c>ShortRules(false)</c>), как в <see cref="WildbgMatchTests"/>.
/// </summary>
public sealed class WildbgStrengthTests(ITestOutputHelper output)
{
    private static readonly ShortRules InternationalRules = new(closedPointBlocksPassage: false);

    private (int NetWins, int HeuristicWins, int Unfinished) PlayHeadToHead(IPositionEvaluator net, DifficultyLevel level, int games, int seed)
    {
        var heuristic = new HeuristicEvaluator();
        int netWins = 0, heuristicWins = 0, unfinished = 0;
        for (var game = 0; game < games; game++)
        {
            var netSelector = new NeuralMctsMoveSelector(InternationalRules, new Random(seed + game), level.PlayoutBudget, level.SearchDepth, net);
            var heuristicSelector = new NeuralMctsMoveSelector(InternationalRules, new Random(seed + 1000 + game), level.PlayoutBudget, level.SearchDepth, heuristic);
            var netIsWhite = game % 2 == 0;
            var white = netIsWhite ? netSelector : heuristicSelector;
            var black = netIsWhite ? heuristicSelector : netSelector;
            var winner = MatchRunner.PlayGame(white, black, InternationalRules, new Random(seed + 2000 + game), PlayerColor.White);
            if (winner is null)
            {
                unfinished++;
            }
            else if (ReferenceEquals(winner, PlayerColor.White) == netIsWhite)
            {
                netWins++;
            }
            else
            {
                heuristicWins++;
            }
        }

        return (netWins, heuristicWins, unfinished);
    }

    private void Report(string set, DifficultyLevel level, int games, int seed, IPositionEvaluator net)
    {
        var (netWins, heuristicWins, unfinished) = PlayHeadToHead(net, level, games, seed);
        output.WriteLine($"STRENGTH {set} {level.RankLabel} budget={level.PlayoutBudget} depth={level.SearchDepth} games={games} seed={seed}: net={netWins} heuristic={heuristicWins} unfinished={unfinished}");
        Assert.Equal(0, unfinished);
    }

    [WildbgStrengthFact(WildbgSet.Pair)]
    public void Пара_сетей_против_эвристической_оценки_на_одинаковом_поиске_девять_кю()
    {
        using var net = WildbgModels.Load(WildbgSet.Pair);
        Report("Pair", DifficultyLevel.Apprentice, 40, 777, net);
        Report("Pair", DifficultyLevel.Apprentice, 200, 4242, net);
    }

    [WildbgStrengthFact(WildbgSet.Single)]
    public void Единая_сеть_против_эвристической_оценки_на_одинаковом_поиске_девять_кю()
    {
        using var net = WildbgModels.Load(WildbgSet.Single);
        Report("Single", DifficultyLevel.Apprentice, 40, 777, net);
        Report("Single", DifficultyLevel.Apprentice, 200, 4242, net);
    }

    [WildbgStrengthFact(WildbgSet.Pair)]
    public void Пара_сетей_против_эвристической_оценки_на_старших_уровнях()
    {
        using var net = WildbgModels.Load(WildbgSet.Pair);
        Report("Pair", DifficultyLevel.Advanced, 100, 777, net);
    }

    [WildbgStrengthFact(WildbgSet.Pair)]
    public void Пара_сетей_против_эвристической_оценки_на_уровне_один_дан()
    {
        using var net = WildbgModels.Load(WildbgSet.Pair);
        Report("Pair", DifficultyLevel.Expert, 20, 777, net);
    }
}
