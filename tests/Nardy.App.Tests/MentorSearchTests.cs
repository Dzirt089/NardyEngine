using Nardy.AI;
using Nardy.App.Services;
using Nardy.App.Tests.Support;
using Nardy.App.ViewModels;

namespace Nardy.App.Tests;

/// <summary>Этап 45: нейросетевой MCTS Наставника, эвристический откат и отмена поиска.</summary>
public sealed class MentorSearchTests
{
    private static readonly IReadOnlyList<int> OpeningDice = new[] { 3, 1 };

    [Fact]
    public void С_готовой_моделью_наставник_возвращает_полный_ход()
    {
        var rules = new ShortRules();

        var moves = MentorSearch.BestTurn(
            rules,
            rules.CreateInitialBoard(),
            PlayerColor.White,
            OpeningDice,
            Evaluators.For(NardyVariant.Short, isReady: true),
            new Random(7),
            CancellationToken.None);

        Assert.Equal(2, moves.Count);
    }

    [Fact]
    public void Без_модели_наставник_использует_эвристический_перебор()
    {
        var rules = new ShortRules();
        var expected = MoveMentor.BestTurn(MoveMentor.EnumerateTurns(
            rules,
            rules.CreateInitialBoard(),
            PlayerColor.White,
            OpeningDice,
            new HeuristicEvaluator()))!.Moves;

        var actual = MentorSearch.BestTurn(
            rules,
            rules.CreateInitialBoard(),
            PlayerColor.White,
            OpeningDice,
            Evaluators.None(),
            new Random(7),
            CancellationToken.None);

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Отменённый_поиск_наставника_прерывается()
    {
        var rules = new ShortRules();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() => MentorSearch.BestTurn(
            rules,
            rules.CreateInitialBoard(),
            PlayerColor.White,
            OpeningDice,
            Evaluators.For(NardyVariant.Short, isReady: true),
            new Random(7),
            cancellation.Token));
    }
}
