namespace Nardy.Tests;

public sealed class HeuristicEvaluatorTests
{
    private readonly HeuristicEvaluator _evaluator = new();

    private static Board Start() => Pos.Rules().CreateInitialBoard();

    private static Board StartWithWhiteOnBar() => Start().WithPoint(Pos.P(24), Pos.White, 1).WithBar(Pos.White, 1);

    [Fact]
    public void Стартовая_позиция_оценивается_ровно_пополам()
    {
        Assert.Equal(0.5f, _evaluator.Evaluate(Start(), Pos.White));
    }

    [Fact]
    public void Оценка_лежит_в_диапазоне_от_нуля_до_единицы()
    {
        var value = _evaluator.Evaluate(StartWithWhiteOnBar(), Pos.White);
        Assert.InRange(value, 0f, 1f);
    }

    [Fact]
    public void Оценки_двух_игроков_в_сумме_дают_единицу()
    {
        var board = StartWithWhiteOnBar();
        var sum = _evaluator.Evaluate(board, Pos.White) + _evaluator.Evaluate(board, Pos.Black);
        Assert.Equal(1f, sum, 5);
    }

    [Fact]
    public void Шашка_на_баре_снижает_оценку()
    {
        Assert.True(_evaluator.Evaluate(StartWithWhiteOnBar(), Pos.White) < 0.5f);
    }

    [Fact]
    public void Все_пятнадцать_выброшенных_шашек_дают_оценку_один()
    {
        var board = Board.CreateEmpty().WithHome(Pos.White, Board.CheckersPerPlayer).WithPoint(Pos.P(20), Pos.Black, 1);
        Assert.Equal(1f, _evaluator.Evaluate(board, Pos.White));
    }

    [Fact]
    public void Выбросивший_все_шашки_противник_даёт_оценку_ноль()
    {
        var board = Board.CreateEmpty().WithHome(Pos.Black, Board.CheckersPerPlayer).WithPoint(Pos.P(10), Pos.White, 1);
        Assert.Equal(0f, _evaluator.Evaluate(board, Pos.White));
    }

    [Fact]
    public void Закрытый_пункт_оценивается_выше_двух_блотов()
    {
        var black = Board.CreateEmpty().WithPoint(Pos.P(4), Pos.Black, 1);
        var closed = black.WithPoint(Pos.P(10), Pos.White, 2);
        var blots = black.WithPoint(Pos.P(10), Pos.White, 1).WithPoint(Pos.P(11), Pos.White, 1);
        Assert.True(_evaluator.Evaluate(closed, Pos.White) > _evaluator.Evaluate(blots, Pos.White));
    }

    [Fact]
    public void Меньший_pip_count_оценивается_выше()
    {
        var black = Board.CreateEmpty().WithPoint(Pos.P(20), Pos.Black, 1);
        var near = black.WithPoint(Pos.P(3), Pos.White, 1);
        var far = black.WithPoint(Pos.P(15), Pos.White, 1);
        Assert.True(_evaluator.Evaluate(near, Pos.White) > _evaluator.Evaluate(far, Pos.White));
    }

    [Fact]
    public void Оценка_без_доски_запрещена()
    {
        Assert.Throws<ArgumentNullException>(() => _evaluator.Evaluate(null!, Pos.White));
    }
}
