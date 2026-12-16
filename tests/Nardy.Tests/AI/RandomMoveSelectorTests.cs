namespace Nardy.Tests;

public sealed class RandomMoveSelectorTests
{
    private const int Seed = 7;

    [Fact]
    public void Случайный_ход_входит_в_список_легальных()
    {
        var board = Pos.Rules().CreateInitialBoard();
        var move = new RandomMoveSelector(Pos.Rules(), new Random(Seed)).SelectMove(board, Dice.Of(6, 5).Values(), Pos.Black);
        var legal = Pos.Rules().MoveGenerator.GenerateLegalMoves(board, Pos.Black, Dice.Of(6, 5).Values());
        Assert.Contains(move, legal);
    }

    [Fact]
    public void Один_seed_даёт_один_и_тот_же_случайный_ход()
    {
        var board = Pos.Rules().CreateInitialBoard();
        var first = new RandomMoveSelector(Pos.Rules(), new Random(Seed)).SelectMove(board, Dice.Of(6, 5).Values(), Pos.White);
        var second = new RandomMoveSelector(Pos.Rules(), new Random(Seed)).SelectMove(board, Dice.Of(6, 5).Values(), Pos.White);
        Assert.Equal(first, second);
    }

    [Fact]
    public void Без_легальных_ходов_возвращает_пропуск()
    {
        var board = Board.CreateEmpty().WithBar(Pos.White, 1).WithPoint(Pos.P(22), Pos.Black, 2);
        var move = new RandomMoveSelector(Pos.Rules(), new Random(Seed)).SelectMove(board, new[] { 3 }, Pos.White);
        Assert.True(move.IsPass);
    }

    [Fact]
    public void Селектор_без_источника_случайности_запрещён()
    {
        Assert.Throws<ArgumentNullException>(() => new RandomMoveSelector(Pos.Rules(), null!));
    }
}
