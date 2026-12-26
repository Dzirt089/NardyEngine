namespace Nardy.Tests;

public sealed class NeuralMctsMoveSelectorTests
{
    private static readonly int[] OneDie = [3];
    private static readonly int[] TwoDice = [3, 1];

    private static NeuralMctsMoveSelector Create(int seed, int budget, int depth, IPositionEvaluator? evaluator = null) =>
        new(Pos.Rules(), new Random(seed), budget, depth, evaluator ?? new HeuristicEvaluator());

    private static StubEvaluator LikesPointFive() =>
        new((board, _) => board.GetCheckers(Pos.P(5), Pos.White) > 0 ? 0.9f : 0.1f);

    private static Board TwoCheckers() =>
        Board.CreateEmpty().WithPoint(Pos.P(8), Pos.White, 1).WithPoint(Pos.P(20), Pos.White, 1);

    [Fact]
    public void Последний_кубик_при_глубине_один_выбирает_шаг_с_лучшей_оценкой_сети()
    {
        var selector = Create(1, 50, 1, LikesPointFive());
        Assert.Equal(Pos.P(5), selector.SelectMove(TwoCheckers(), OneDie, Pos.White).To);
    }

    [Fact]
    public void Единственный_легальный_шаг_возвращается_без_поиска()
    {
        var board = Board.CreateEmpty().WithPoint(Pos.P(8), Pos.White, 1);
        var move = Create(1, 10, 1).SelectMove(board, OneDie, Pos.White);
        Assert.Equal(Pos.P(5), move.To);
    }

    [Fact]
    public void Без_легальных_шагов_возвращается_пропуск()
    {
        var board = Board.CreateEmpty().WithBar(Pos.White, 1)
            .WithPoint(Pos.P(22), Pos.Black, 2);
        var move = Create(1, 10, 1).SelectMove(board, [3], Pos.White);
        Assert.True(move.IsPass);
    }

    [Fact]
    public void Выбранный_шаг_всегда_легален()
    {
        var board = Fixtures.Start();
        var move = Create(5, 40, 2).SelectMove(board, TwoDice, Pos.White);
        var legal = Pos.Rules().MoveGenerator.GenerateLegalMoves(board, Pos.White, TwoDice);
        Assert.Contains(move, legal);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Поиск_любой_глубины_возвращает_легальный_шаг(int depth)
    {
        var board = Fixtures.Start();
        var move = Create(11, 20, depth).SelectMove(board, TwoDice, Pos.White);
        var legal = Pos.Rules().MoveGenerator.GenerateLegalMoves(board, Pos.White, TwoDice);
        Assert.Contains(move, legal);
    }

    [Fact]
    public void При_одинаковом_seed_выбор_совпадает()
    {
        var first = Create(77, 40, 2).SelectMove(Fixtures.Start(), TwoDice, Pos.White);
        var second = Create(77, 40, 2).SelectMove(Fixtures.Start(), TwoDice, Pos.White);
        Assert.Equal(first, second);
    }

    [Fact]
    public void Селектор_с_моделью_из_фикстуры_детерминирован_при_фиксированном_seed()
    {
        using var evaluator = Fixtures.LoadedEvaluator();
        var first = Create(2026, 30, 2, evaluator).SelectMove(Fixtures.Start(), TwoDice, Pos.White);
        var second = Create(2026, 30, 2, evaluator).SelectMove(Fixtures.Start(), TwoDice, Pos.White);
        Assert.Equal(first, second);
    }

    [Fact]
    public void Селектор_с_моделью_из_фикстуры_возвращает_легальный_шаг()
    {
        using var evaluator = Fixtures.LoadedEvaluator();
        var board = Fixtures.Start();
        var move = Create(3, 30, 3, evaluator).SelectMove(board, TwoDice, Pos.Black);
        var legal = Pos.Rules().MoveGenerator.GenerateLegalMoves(board, Pos.Black, TwoDice);
        Assert.Contains(move, legal);
    }

    [Fact]
    public void Неготовый_оценщик_запрещён()
    {
        var notReady = new StubEvaluator((_, _) => 0.5f, isReady: false);
        Assert.Throws<DomainException>(() => Create(1, 10, 1, notReady));
    }

    [Fact]
    public void Нулевой_бюджет_запрещён()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(1, 0, 1));
    }

    [Fact]
    public void Нулевая_глубина_запрещена()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(1, 10, 0));
    }

    [Fact]
    public void Селектор_без_источника_случайности_запрещён()
    {
        Assert.Throws<ArgumentNullException>(() => new NeuralMctsMoveSelector(Pos.Rules(), null!, 10, 1, new HeuristicEvaluator()));
    }

    [Fact]
    public void Селектор_без_оценщика_запрещён()
    {
        Assert.Throws<ArgumentNullException>(() => new NeuralMctsMoveSelector(Pos.Rules(), new Random(1), 10, 1, null!));
    }

    [Fact]
    public void Отрицательная_ширина_поиска_запрещена()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new NeuralMctsMoveSelector(Pos.Rules(), new Random(1), 10, 1, new HeuristicEvaluator(), searchWidth: -1));
    }

    [Fact]
    public void Отрицательная_температура_выбора_запрещена()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new NeuralMctsMoveSelector(Pos.Rules(), new Random(1), 10, 1, new HeuristicEvaluator(), searchTemperature: -0.1f));
    }

    [Fact]
    public void Слишком_большая_доля_случайных_ходов_запрещена()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new NeuralMctsMoveSelector(Pos.Rules(), new Random(1), 10, 1, new HeuristicEvaluator(), randomMovePercent: 101));
    }

    [Fact]
    public void Нулевой_предел_глубоких_позиций_запрещён()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new NeuralMctsMoveSelector(Pos.Rules(), new Random(1), 10, 2, new HeuristicEvaluator(), deepEndpointLimit: 0));
    }

    [Fact]
    public void Выбор_с_температурой_детерминирован_при_фиксированном_seed()
    {
        var first = new NeuralMctsMoveSelector(Pos.Rules(), new Random(99), 40, 1, new HeuristicEvaluator(), searchTemperature: 0.2f)
            .SelectMove(Fixtures.Start(), TwoDice, Pos.White);
        var second = new NeuralMctsMoveSelector(Pos.Rules(), new Random(99), 40, 1, new HeuristicEvaluator(), searchTemperature: 0.2f)
            .SelectMove(Fixtures.Start(), TwoDice, Pos.White);
        Assert.Equal(first, second);
    }

    [Fact]
    public void Выбор_с_ограниченной_шириной_возвращает_легальный_шаг()
    {
        var board = Fixtures.Start();
        var selector = new NeuralMctsMoveSelector(Pos.Rules(), new Random(5), 40, 1, new HeuristicEvaluator(), searchWidth: 1);
        var move = selector.SelectMove(board, TwoDice, Pos.White);
        var legal = Pos.Rules().MoveGenerator.GenerateLegalMoves(board, Pos.White, TwoDice);
        Assert.Contains(move, legal);
    }

    [Fact]
    public void Полностью_случайный_режим_возвращает_легальный_шаг()
    {
        var board = Fixtures.Start();
        var selector = new NeuralMctsMoveSelector(Pos.Rules(), new Random(5), 10, 1, new HeuristicEvaluator(), randomMovePercent: 100);
        var move = selector.SelectMove(board, TwoDice, Pos.White);
        var legal = Pos.Rules().MoveGenerator.GenerateLegalMoves(board, Pos.White, TwoDice);
        Assert.Contains(move, legal);
    }

    [Fact]
    public void Отменённый_поиск_прерывается_до_выбора_шага()
    {
        var selector = Create(1, 40, 2);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(
            () => selector.SelectMove(Fixtures.Start(), TwoDice, Pos.White, cancellation.Token));
    }
}
