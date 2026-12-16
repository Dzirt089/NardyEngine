namespace Nardy.Tests;

public sealed class LongMoveSelectorTests
{
    private readonly LongRules _rules = new();

    private static Board LockedPosition()
    {
        var board = Board.CreateEmpty().WithPoint(Pos.P(20), Pos.White, 1);
        for (var point = 14; point <= 19; point++)
        {
            board = board.WithPoint(Pos.P(point), Pos.Black, 1);
        }

        return board;
    }

    [Fact]
    public void Эвристический_селектор_возвращает_легальный_ход()
    {
        var selector = new LongHeuristicMoveSelector(_rules, new Random(1));
        var dice = new[] { 3, 2 };
        var move = selector.SelectMove(_rules.CreateInitialBoard(), dice, Pos.White);
        Assert.Contains(move, _rules.MoveGenerator.GenerateLegalMoves(_rules.CreateInitialBoard(), Pos.White, dice));
    }

    [Fact]
    public void Эвристический_селектор_пасует_при_запертой_шашке()
    {
        var selector = new LongHeuristicMoveSelector(_rules, new Random(1));
        Assert.True(selector.SelectMove(LockedPosition(), new[] { 3, 2 }, Pos.White).IsPass);
    }

    [Fact]
    public void Эвристический_селектор_предпочитает_продвинуть_шашку_на_большее_число_пипов()
    {
        var board = Board.CreateEmpty().WithPoint(Pos.P(20), Pos.White, 1).WithPoint(Pos.P(12), Pos.Black, 15);
        var selector = new LongHeuristicMoveSelector(_rules, new Random(1));
        Assert.Equal(6, selector.SelectMove(board, new[] { 6, 1 }, Pos.White).Die);
    }

    [Fact]
    public void Эвристический_селектор_с_одним_seed_повторяет_выбор()
    {
        var dice = new[] { 4, 1 };
        var first = new LongHeuristicMoveSelector(_rules, new Random(7)).SelectMove(_rules.CreateInitialBoard(), dice, Pos.White);
        var second = new LongHeuristicMoveSelector(_rules, new Random(7)).SelectMove(_rules.CreateInitialBoard(), dice, Pos.White);
        Assert.Equal(first, second);
    }

    [Fact]
    public void MCTS_длинных_нард_возвращает_легальный_ход()
    {
        var selector = new LongMctsMoveSelector(_rules, new Random(1), 40);
        var dice = new[] { 5, 3 };
        var move = selector.SelectMove(_rules.CreateInitialBoard(), dice, Pos.White);
        Assert.Contains(move, _rules.MoveGenerator.GenerateLegalMoves(_rules.CreateInitialBoard(), Pos.White, dice));
    }

    [Fact]
    public void MCTS_длинных_нард_пасует_при_запертой_шашке()
    {
        var selector = new LongMctsMoveSelector(_rules, new Random(1), 40);
        Assert.True(selector.SelectMove(LockedPosition(), new[] { 3, 2 }, Pos.White).IsPass);
    }

    [Fact]
    public void MCTS_длинных_нард_с_одним_seed_повторяет_выбор()
    {
        var dice = new[] { 6, 2 };
        var first = new LongMctsMoveSelector(_rules, new Random(5), 40).SelectMove(_rules.CreateInitialBoard(), dice, Pos.White);
        var second = new LongMctsMoveSelector(_rules, new Random(5), 40).SelectMove(_rules.CreateInitialBoard(), dice, Pos.White);
        Assert.Equal(first, second);
    }

    [Fact]
    public void MCTS_длинных_нард_с_нулевым_бюджетом_запрещён()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new LongMctsMoveSelector(_rules, new Random(1), 0));
    }
}
