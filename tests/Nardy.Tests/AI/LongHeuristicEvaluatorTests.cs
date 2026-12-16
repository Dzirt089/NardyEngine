namespace Nardy.Tests;

public sealed class LongHeuristicEvaluatorTests
{
    private readonly LongHeuristicEvaluator _evaluator = new();
    private readonly LongRules _rules = new();

    [Fact]
    public void Оценщик_длинных_нард_всегда_готов()
    {
        Assert.True(_evaluator.IsReady);
    }

    [Fact]
    public void Стартовая_позиция_симметрична_и_равна_половине()
    {
        Assert.Equal(0.5f, _evaluator.Evaluate(_rules.CreateInitialBoard(), Pos.White));
    }

    [Fact]
    public void Оценки_сторон_в_сумме_дают_единицу()
    {
        var board = _rules.CreateInitialBoard().ApplyMove(Move.Play(Pos.P(24), Pos.P(20), 4).AsHeadStep(false), Pos.White);
        Assert.Equal(1f, _evaluator.Evaluate(board, Pos.White) + _evaluator.Evaluate(board, Pos.Black), 3);
    }

    [Fact]
    public void Выигранная_позиция_оценивается_единицей()
    {
        var board = Board.CreateEmpty().WithHome(Pos.White, 15).WithPoint(Pos.P(12), Pos.Black, 15);
        Assert.Equal(1f, _evaluator.Evaluate(board, Pos.White));
    }

    [Fact]
    public void Проигранная_позиция_оценивается_нулём()
    {
        var board = Board.CreateEmpty().WithHome(Pos.White, 15).WithPoint(Pos.P(12), Pos.Black, 15);
        Assert.Equal(0f, _evaluator.Evaluate(board, Pos.Black));
    }

    [Fact]
    public void Продвижение_шашек_повышает_оценку()
    {
        var start = _rules.CreateInitialBoard();
        var advanced = start.ApplyMove(Move.Play(Pos.P(24), Pos.P(18), 6).AsHeadStep(false), Pos.White);
        Assert.True(_evaluator.Evaluate(advanced, Pos.White) > _evaluator.Evaluate(start, Pos.White));
    }

    [Fact]
    public void Оценка_всегда_в_диапазоне_от_нуля_до_единицы_на_середине_партии()
    {
        var board = Board.CreateEmpty()
            .WithPoint(Pos.P(20), Pos.White, 5).WithPoint(Pos.P(9), Pos.White, 10)
            .WithPoint(Pos.P(7), Pos.Black, 6).WithPoint(Pos.P(15), Pos.Black, 9);
        var value = _evaluator.Evaluate(board, Pos.White);
        Assert.InRange(value, 0f, 1f);
    }

    [Fact]
    public void Оценка_без_доски_запрещена()
    {
        Assert.Throws<ArgumentNullException>(() => _evaluator.Evaluate(null!, Pos.White));
    }
}
