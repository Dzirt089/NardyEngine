namespace Nardy.Tests;

/// <summary>
/// Матчи ИИ против ИИ в длинных нардах на фиксированных seed (AGENTS_NARDY.md §6: не менее 10 партий).
/// Пороги выбраны до первого запуска и записаны в docs/superpowers/plans/04-long-nardy.md §5.
/// Эти матчи проверяют механику правил и поиска, а не силу обученной сети (её для длинных нард нет, D-007).
/// </summary>
public sealed class LongMatchTests
{
    private const int Seed = 2027;
    private const int HeuristicGames = 20;
    private const int HeuristicThreshold = 14;
    private const int MctsGames = 10;
    private const int MctsThreshold = 7;

    /// <summary>
    /// Бюджет playout-ов в матче MCTS. Полный бюджет уровня 15 кю (200) в длинных нардах слишком медленен для набора
    /// тестов: партии длинные, а каждый ход — сотни playout-ов; поэтому матч проверяет механику поиска малым бюджетом.
    /// </summary>
    private const int MatchPlayoutBudget = 20;

    private static readonly LongRules Rules = new();

    /// <summary>Серия 20 кю против 30 кю считается один раз: тесты читают один детерминированный результат.</summary>
    private static readonly Lazy<SeriesResult> BeginnerVsNovice = new(() =>
        MatchRunner.PlaySeries(DifficultyLevel.Beginner, DifficultyLevel.Novice, HeuristicGames, Seed, Rules));

    private static readonly Lazy<SeriesResult> MctsVsNovice = new(PlayMctsSeries);

    private static SeriesResult PlayMctsSeries()
    {
        int strongWins = 0, weakWins = 0, unfinished = 0;
        for (var game = 0; game < MctsGames; game++)
        {
            IMoveSelector strong = new LongMctsMoveSelector(Rules, new Random(Seed + game), MatchPlayoutBudget);
            var weak = AiFactory.Create(NardyVariant.Long, DifficultyLevel.Novice, null, new Random(Seed + 1000 + game));
            var strongIsWhite = game % 2 == 0;
            var winner = MatchRunner.PlayGame(
                strongIsWhite ? strong : weak, strongIsWhite ? weak : strong, Rules, new Random(Seed + 2000 + game), PlayerColor.White);
            if (winner is null)
            {
                unfinished++;
            }
            else if (ReferenceEquals(winner, PlayerColor.White) == strongIsWhite)
            {
                strongWins++;
            }
            else
            {
                weakWins++;
            }
        }

        return new SeriesResult(strongWins, weakWins, unfinished);
    }

    [Fact]
    public void Двадцать_кю_выигрывает_у_тридцати_кю_в_длинных_нардах_не_менее_14_партий_из_20()
    {
        Assert.True(BeginnerVsNovice.Value.StrongWins >= HeuristicThreshold, $"Выиграно {BeginnerVsNovice.Value.StrongWins} из {HeuristicGames}.");
    }

    [Fact]
    public void Все_двадцать_партий_длинных_нард_доходят_до_конца()
    {
        Assert.Equal(0, BeginnerVsNovice.Value.Unfinished);
    }

    [Fact]
    public void MCTS_длинных_нард_выигрывает_у_тридцати_кю_не_менее_7_партий_из_10()
    {
        Assert.True(MctsVsNovice.Value.StrongWins >= MctsThreshold, $"Выиграно {MctsVsNovice.Value.StrongWins} из {MctsGames}.");
    }

    [Fact]
    public void Все_десять_партий_MCTS_длинных_нард_доходят_до_конца()
    {
        Assert.Equal(0, MctsVsNovice.Value.Unfinished);
    }

    [Fact]
    public void Серия_длинных_нард_с_одним_seed_повторяется_побитно()
    {
        var again = MatchRunner.PlaySeries(DifficultyLevel.Beginner, DifficultyLevel.Novice, HeuristicGames, Seed, Rules);
        Assert.Equal(BeginnerVsNovice.Value, again);
    }
}
