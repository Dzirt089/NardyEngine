using Nardy.AI;
using Nardy.App.Controls;
using Nardy.App.Services;
using Nardy.App.Tests.Support;
using Nardy.App.ViewModels;

namespace Nardy.App.Tests;

/// <summary>Наставник: перебор вариантов хода, подсказка и оценка сыгранного хода (спека 18).</summary>
public sealed class MentorTests
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(60);
    private static readonly IReadOnlyList<int> OpeningDice = new[] { 3, 1 };

    private static IReadOnlyList<TurnOption> OpeningOptions()
    {
        var rules = new ShortRules();
        return MoveMentor.EnumerateTurns(rules, rules.CreateInitialBoard(), PlayerColor.White, OpeningDice, new HeuristicEvaluator());
    }

    private static TurnReview ReviewOpening(Func<IReadOnlyList<TurnOption>, TurnOption> pick)
    {
        var rules = new ShortRules();
        var played = pick(OpeningOptions()).Result;
        return MoveMentor.Review(rules, rules.CreateInitialBoard(), PlayerColor.White, OpeningDice, played, new HeuristicEvaluator())!;
    }

    private static ViewModelFixture RolledFixture()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.SelectedLevel = fixture.ViewModel.Levels[0];
        fixture.ViewModel.NewGame();
        fixture.ViewModel.Roll();
        return fixture;
    }

    private static async Task PumpUntilAsync(ViewModelFixture fixture, Func<bool> done)
    {
        for (var attempt = 0; attempt < 600 && !done(); attempt++)
        {
            await fixture.Dispatcher.WaitForPostAsync(Wait);
            fixture.Dispatcher.RunAll();
        }
    }

    private static async Task<ViewModelFixture> OpponentMovedFixtureAsync()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.SelectedLevel = fixture.ViewModel.Levels[0];
        fixture.ForceHumanColor(PlayerColor.White);
        fixture.ViewModel.Roll();
        while (fixture.ViewModel.Game.CurrentPlayer == fixture.ViewModel.HumanPlayer
               && fixture.ViewModel.Game.GetLegalMoves() is { Count: > 0 } legal)
        {
            fixture.ViewModel.PlayMove(legal[0]);
        }

        fixture.ViewModel.EndTurn();
        await PumpUntilAsync(
            fixture,
            () => !fixture.ViewModel.IsAiThinking && fixture.ViewModel.Game.CurrentPlayer == fixture.ViewModel.HumanPlayer);
        if (fixture.ViewModel.Game.Dice is null)
        {
            fixture.ViewModel.Roll();
        }

        return fixture;
    }

    [Fact]
    public void В_начальной_позиции_у_хода_несколько_вариантов()
    {
        Assert.True(OpeningOptions().Count > 1);
    }

    [Fact]
    public void Лучший_вариант_имеет_наибольшую_оценку()
    {
        var options = OpeningOptions();
        var best = MoveMentor.BestTurn(options);

        Assert.Equal(options.Max(option => option.Score), best!.Score);
    }

    [Fact]
    public void Каждый_вариант_использует_оба_кубика()
    {
        Assert.All(OpeningOptions(), option => Assert.Equal(2, option.Moves.Count));
    }

    [Fact]
    public void Сыгранный_лучший_ход_оценивается_как_отлично()
    {
        var review = ReviewOpening(options => MoveMentor.BestTurn(options)!);

        Assert.Equal(MoveGrade.Excellent, review.Grade);
    }

    [Fact]
    public void Сыгранный_худший_ход_оценивается_как_ошибка()
    {
        var review = ReviewOpening(options => options.MinBy(option => option.Score)!);

        Assert.Equal(MoveGrade.Mistake, review.Grade);
    }

    [Fact]
    public void Потеря_десяти_процентов_это_хорошо()
    {
        Assert.Equal(MoveGrade.Good, MoveMentor.Grade(0.1f));
    }

    [Fact]
    public void Потеря_тридцати_процентов_это_неточность()
    {
        Assert.Equal(MoveGrade.Inaccuracy, MoveMentor.Grade(0.3f));
    }

    [Fact]
    public void Без_потери_ход_отличный()
    {
        Assert.Equal(MoveGrade.Excellent, MoveMentor.Grade(0f));
    }

    [Fact]
    public void Неточность_и_ошибка_считаются_промахами()
    {
        Assert.True(MoveGrade.Inaccuracy.IsMistake && MoveGrade.Mistake.IsMistake && !MoveGrade.Good.IsMistake);
    }

    [Fact]
    public void Без_загруженной_модели_наставник_берёт_эвристику_длинных_нард()
    {
        Assert.IsType<LongHeuristicEvaluator>(MentorEvaluator.For(NardyVariant.Long, Evaluators.None()));
    }

    [Fact]
    public void Подсказка_недоступна_пока_кубики_не_брошены()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.SelectedLevel = fixture.ViewModel.Levels[0];
        fixture.ViewModel.LoadPosition(fixture.ViewModel.Game.Board, PlayerColor.White);

        Assert.False(fixture.ViewModel.CanHint);
    }

    [Fact]
    public void После_броска_подсказка_доступна()
    {
        Assert.True(RolledFixture().ViewModel.CanHint);
    }

    [Fact]
    public async Task Подсказка_рисует_стрелки_на_доске()
    {
        var fixture = RolledFixture();
        fixture.ViewModel.ShowHint();
        await PumpUntilAsync(fixture, () => fixture.ViewModel.Board.HintArrows.Count > 0);

        Assert.NotEmpty(fixture.ViewModel.Board.HintArrows);
    }

    [Fact]
    public async Task Шаг_после_подсказки_убирает_стрелки()
    {
        var fixture = RolledFixture();
        fixture.ViewModel.ShowHint();
        await PumpUntilAsync(fixture, () => fixture.ViewModel.Board.HintArrows.Count > 0);
        fixture.ViewModel.PlayMove(fixture.ViewModel.Game.GetLegalMoves()[0]);

        Assert.Empty(fixture.ViewModel.Board.HintArrows);
    }

    [Fact]
    public async Task Подсказка_скрывает_стрелки_и_маркеры_прошлого_хода_соперника()
    {
        var fixture = await OpponentMovedFixtureAsync();
        Assert.NotEmpty(fixture.ViewModel.Board.OpponentArrows);
        fixture.ViewModel.ShowHint();
        await PumpUntilAsync(fixture, () => fixture.ViewModel.Board.HintArrows.Count > 0);

        Assert.Empty(fixture.ViewModel.Board.OpponentArrows);
        Assert.Empty(fixture.ViewModel.Board.LastMovePoints);
    }

    [Fact]
    public async Task После_снятия_подсказки_стрелки_соперника_возвращаются()
    {
        var fixture = await OpponentMovedFixtureAsync();
        fixture.ViewModel.ShowHint();
        await PumpUntilAsync(fixture, () => fixture.ViewModel.Board.HintArrows.Count > 0);
        var source = fixture.ViewModel.Game.GetLegalMoves().First(move => !move.IsPass && !move.IsBarEntry).From.Number;

        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(source));

        Assert.Empty(fixture.ViewModel.Board.HintArrows);
        Assert.NotEmpty(fixture.ViewModel.Board.OpponentArrows);
    }

    [Fact]
    public async Task После_окончания_хода_появляется_оценка()
    {
        var fixture = RolledFixture();
        while (fixture.ViewModel.Game.CurrentPlayer == fixture.ViewModel.HumanPlayer && fixture.ViewModel.Game.GetLegalMoves() is { Count: > 0 } legal)
        {
            fixture.ViewModel.PlayMove(legal[0]);
        }

        fixture.ViewModel.EndTurn();
        await PumpUntilAsync(fixture, () => fixture.ViewModel.ReviewText.Length > 0);

        Assert.StartsWith("Оценка хода:", fixture.ViewModel.ReviewText);
    }

    [Fact]
    public void Строка_панели_не_повторяет_подсказку_над_доской()
    {
        Assert.DoesNotContain("Выберите шашку", RolledFixture().ViewModel.ActionNoteText);
    }

    [Fact]
    public async Task Подсказка_после_броска_берётся_из_фонового_расчёта()
    {
        var evaluator = new CountingEvaluator();
        var provider = new EvaluatorProvider(new Dictionary<NardyVariant, IPositionEvaluator>
        {
            [NardyVariant.Short] = evaluator,
        });
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, provider);
        fixture.ViewModel.SelectedLevel = fixture.ViewModel.Levels[0];
        fixture.ViewModel.NewGame();
        fixture.ViewModel.Roll();
        await fixture.Dispatcher.WaitForPostAsync(Wait);
        fixture.Dispatcher.RunAll();
        var callsBeforeHint = evaluator.Calls;

        fixture.ViewModel.ShowHint();

        Assert.NotEmpty(fixture.ViewModel.Board.HintArrows);
        Assert.Equal(callsBeforeHint, evaluator.Calls);
    }

    private sealed class CountingEvaluator : IPositionEvaluator
    {
        private int _calls;

        public bool IsReady => true;

        public int Calls => Volatile.Read(ref _calls);

        public float Evaluate(Board board, PlayerColor player)
        {
            Interlocked.Increment(ref _calls);
            return 0f;
        }
    }
}
