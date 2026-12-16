namespace Nardy.Tests;

public sealed class HeuristicMoveSelectorTests
{
    private const int Seed = 42;

    private static HeuristicMoveSelector Selector(int seed = Seed) => new(Pos.Rules(), new Random(seed));

    [Fact]
    public void Берёт_одинокую_шашку_противника_если_это_возможно()
    {
        var board = Board.CreateEmpty()
            .WithPoint(Pos.P(10), Pos.White, 1)
            .WithPoint(Pos.P(20), Pos.White, 1)
            .WithPoint(Pos.P(7), Pos.Black, 1);
        var move = Selector().SelectMove(board, new[] { 3 }, Pos.White);
        Assert.Equal(Move.Play(Pos.P(10), Pos.P(7), 3), move);
    }

    [Fact]
    public void Закрывает_пункт_когда_это_возможно()
    {
        var board = Board.CreateEmpty()
            .WithPoint(Pos.P(13), Pos.White, 1)
            .WithPoint(Pos.P(9), Pos.White, 1)
            .WithPoint(Pos.P(20), Pos.White, 1);
        var move = Selector().SelectMove(board, new[] { 4 }, Pos.White);
        Assert.Equal(Move.Play(Pos.P(13), Pos.P(9), 4), move);
    }

    [Fact]
    public void Не_оставляет_блот_под_ударом_если_есть_безопасный_ход()
    {
        var board = Board.CreateEmpty()
            .WithPoint(Pos.P(20), Pos.White, 2)
            .WithPoint(Pos.P(3), Pos.White, 1)
            .WithPoint(Pos.P(15), Pos.Black, 1);
        var move = Selector().SelectMove(board, new[] { 1 }, Pos.White);
        Assert.Equal(Move.Play(Pos.P(3), Pos.P(2), 1), move);
    }

    [Fact]
    public void Взятие_важнее_закрытия_пункта()
    {
        var board = Board.CreateEmpty()
            .WithPoint(Pos.P(10), Pos.White, 1)
            .WithPoint(Pos.P(13), Pos.White, 1)
            .WithPoint(Pos.P(9), Pos.White, 1)
            .WithPoint(Pos.P(7), Pos.Black, 1);
        var move = Selector().SelectMove(board, new[] { 3 }, Pos.White);
        Assert.Equal(Move.Play(Pos.P(10), Pos.P(7), 3), move);
    }

    [Fact]
    public void Без_легальных_ходов_возвращает_пропуск()
    {
        var board = Board.CreateEmpty().WithBar(Pos.White, 1).WithPoint(Pos.P(22), Pos.Black, 2);
        Assert.True(Selector().SelectMove(board, new[] { 3 }, Pos.White).IsPass);
    }

    [Fact]
    public void Выбранный_ход_входит_в_список_легальных()
    {
        var board = Pos.Rules().CreateInitialBoard();
        var move = Selector().SelectMove(board, Dice.Of(3, 1).Values(), Pos.White);
        var legal = Pos.Rules().MoveGenerator.GenerateLegalMoves(board, Pos.White, Dice.Of(3, 1).Values());
        Assert.Contains(move, legal);
    }

    [Fact]
    public void Один_seed_даёт_один_и_тот_же_ход()
    {
        var board = Pos.Rules().CreateInitialBoard();
        var first = Selector().SelectMove(board, Dice.Of(3, 1).Values(), Pos.White);
        var second = Selector().SelectMove(board, Dice.Of(3, 1).Values(), Pos.White);
        Assert.Equal(first, second);
    }

    [Fact]
    public void Перегрузка_с_кубиками_выбирает_тот_же_ход_что_и_со_списком_значений()
    {
        var board = Pos.Rules().CreateInitialBoard();
        IMoveSelector byDice = Selector();
        var viaDice = byDice.SelectMove(board, Dice.Of(3, 1), Pos.White);
        var viaList = Selector().SelectMove(board, Dice.Of(3, 1).Values(), Pos.White);
        Assert.Equal(viaList, viaDice);
    }

    [Fact]
    public void Селектор_без_правил_запрещён()
    {
        Assert.Throws<ArgumentNullException>(() => new HeuristicMoveSelector(null!, new Random(Seed)));
    }
}
