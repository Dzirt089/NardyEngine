namespace Nardy.Tests;

/// <summary>
/// Матч уровня 9 кю (нейросеть wildbg) против 20 кю (эвристика, 15 % случайных ходов), 10 партий, seed фиксирован.
/// Порог задан до первого запуска: не менее 7 побед из 10 (при равной силе вероятность такого исхода 17 %, при реальном
/// превосходстве — почти 1; тест ловит поломку кодировщика, а не измеряет силу). Результат серии не подгоняется под порог.
/// Правила — международный проход <c>ShortRules(false)</c>, как в MatchTests: при строгом правиле проекта партии заходят в вечную
/// блокировку (первый прогон со строгим правилом: 10 партий из 10 не закончены), и сеть wildbg обучена на международных правилах.
/// </summary>
public sealed class WildbgMatchTests
{
    private const int Games = 10;
    private const int Seed = 20261216;
    private const int MinimumWins = 7;

    private static readonly ShortRules InternationalRules = new(closedPointBlocksPassage: false);

    private static SeriesResult Play(WildbgSet set)
    {
        using var evaluator = WildbgModels.Load(set);
        return MatchRunner.PlaySeries(DifficultyLevel.Apprentice, DifficultyLevel.Beginner, Games, Seed, InternationalRules, evaluator);
    }

    [WildbgModelFact(WildbgSet.Pair)]
    public void Девять_кю_с_парой_сетей_wildbg_выигрывает_у_двадцати_кю_не_менее_семи_партий_из_десяти()
    {
        var result = Play(WildbgSet.Pair);
        Assert.True(result.StrongWins >= MinimumWins, $"Побед 9 кю: {result.StrongWins}, поражений: {result.WeakWins}, не закончено: {result.Unfinished}.");
    }

    [WildbgModelFact(WildbgSet.Single)]
    public void Девять_кю_с_единой_сетью_wildbg_выигрывает_у_двадцати_кю_не_менее_семи_партий_из_десяти()
    {
        var result = Play(WildbgSet.Single);
        Assert.True(result.StrongWins >= MinimumWins, $"Побед 9 кю: {result.StrongWins}, поражений: {result.WeakWins}, не закончено: {result.Unfinished}.");
    }
}
