namespace Nardy.Tests;

public sealed class MctsMoveSelectorTests
{
    private const int Seed = 5;
    private const int SmallBudget = 40;

    private static readonly ShortRules Rules = new(closedPointBlocksPassage: false);

    private static MctsMoveSelector Selector(int budget = SmallBudget) => new(Rules, new Random(Seed), budget);

    [Fact]
    public void Один_seed_даёт_один_и_тот_же_ход()
    {
        var board = Rules.CreateInitialBoard();
        var first = Selector().SelectMove(board, Dice.Of(3, 1).Values(), Pos.White);
        var second = Selector().SelectMove(board, Dice.Of(3, 1).Values(), Pos.White);
        Assert.Equal(first, second);
    }

    [Fact]
    public void Выбранный_ход_входит_в_список_легальных()
    {
        var board = Rules.CreateInitialBoard();
        var move = Selector().SelectMove(board, Dice.Of(3, 1).Values(), Pos.White);
        var legal = Rules.MoveGenerator.GenerateLegalMoves(board, Pos.White, Dice.Of(3, 1).Values());
        Assert.Contains(move, legal);
    }

    [Fact]
    public void Единственный_легальный_ход_возвращается_без_поиска()
    {
        var board = Board.CreateEmpty().WithBar(Pos.White, 1);
        Assert.Equal(Move.BarEntry(Pos.P(22), 3), Selector().SelectMove(board, new[] { 3 }, Pos.White));
    }

    [Fact]
    public void Без_легальных_ходов_возвращает_пропуск()
    {
        var board = Board.CreateEmpty().WithBar(Pos.White, 1).WithPoint(Pos.P(22), Pos.Black, 2);
        Assert.True(Selector().SelectMove(board, new[] { 3 }, Pos.White).IsPass);
    }

    [Fact]
    public void Нулевой_бюджет_запрещён()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Selector(0));
    }

    [Fact]
    public void Селектор_без_источника_случайности_запрещён()
    {
        Assert.Throws<ArgumentNullException>(() => new MctsMoveSelector(Pos.Rules(), null!, SmallBudget));
    }

    [Fact]
    public void Бюджет_меньше_числа_ходов_всё_равно_даёт_легальный_ход()
    {
        var board = Rules.CreateInitialBoard();
        var move = Selector(1).SelectMove(board, Dice.Of(6, 5).Values(), Pos.White);
        var legal = Rules.MoveGenerator.GenerateLegalMoves(board, Pos.White, Dice.Of(6, 5).Values());
        Assert.Contains(move, legal);
    }
}
