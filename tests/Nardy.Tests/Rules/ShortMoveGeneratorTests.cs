namespace Nardy.Tests;

public sealed class ShortMoveGeneratorTests
{
    private static IMoveGenerator Generator() => Pos.Rules().MoveGenerator;

    [Fact]
    public void Дубль_даёт_последовательности_из_четырёх_ходов()
    {
        var board = Board.CreateEmpty().WithPoint(Pos.P(20), Pos.White, 4);
        var sequences = Generator().GenerateSequences(board, Pos.White, Dice.Of(2, 2));
        Assert.All(sequences, sequence => Assert.Equal(4, sequence.Count));
    }

    [Fact]
    public void Дубль_даёт_хотя_бы_одну_последовательность()
    {
        var board = Board.CreateEmpty().WithPoint(Pos.P(20), Pos.White, 4);
        Assert.NotEmpty(Generator().GenerateSequences(board, Pos.White, Dice.Of(2, 2)));
    }

    [Fact]
    public void Дубль_когда_играются_только_три_хода_даёт_три_хода()
    {
        var board = Board.CreateEmpty()
            .WithPoint(Pos.P(9), Pos.White, 1)
            .WithPoint(Pos.P(1), Pos.Black, 2);
        var sequences = Generator().GenerateSequences(board, Pos.White, Dice.Of(2, 2));
        Assert.All(sequences, sequence => Assert.Equal(3, sequence.Count));
    }

    [Fact]
    public void Обычный_бросок_даёт_последовательности_из_двух_ходов()
    {
        var board = Board.CreateEmpty().WithPoint(Pos.P(20), Pos.White, 3);
        var sequences = Generator().GenerateSequences(board, Pos.White, Dice.Of(4, 2));
        Assert.All(sequences, sequence => Assert.Equal(2, sequence.Count));
    }

    [Fact]
    public void Если_играется_только_один_кубик_то_это_единственный_ход()
    {
        var board = Board.CreateEmpty()
            .WithPoint(Pos.P(8), Pos.White, 1)
            .WithPoint(Pos.P(5), Pos.Black, 2);
        var moves = Generator().GenerateLegalMoves(board, Pos.White, Dice.Of(1, 3).Values());
        Assert.Equal(Move.Play(Pos.P(8), Pos.P(7), 1), Assert.Single(moves));
    }

    [Fact]
    public void Если_можно_сыграть_любой_но_не_оба_кубика_обязателен_больший()
    {
        var board = Board.CreateEmpty()
            .WithPoint(Pos.P(10), Pos.White, 1)
            .WithPoint(Pos.P(5), Pos.Black, 2);
        var moves = Generator().GenerateLegalMoves(board, Pos.White, Dice.Of(2, 3).Values());
        Assert.Equal(Move.Play(Pos.P(10), Pos.P(7), 3), Assert.Single(moves));
    }

    [Fact]
    public void Меньший_кубик_не_предлагается_если_играется_только_больший()
    {
        var board = Board.CreateEmpty()
            .WithPoint(Pos.P(10), Pos.White, 1)
            .WithPoint(Pos.P(5), Pos.Black, 2);
        var moves = Generator().GenerateLegalMoves(board, Pos.White, Dice.Of(2, 3).Values());
        Assert.DoesNotContain(Move.Play(Pos.P(10), Pos.P(8), 2), moves);
    }

    [Fact]
    public void Без_легальных_ходов_последовательностей_нет()
    {
        var board = Board.CreateEmpty()
            .WithPoint(Pos.P(13), Pos.White, 1)
            .WithPoint(Pos.P(12), Pos.Black, 2)
            .WithPoint(Pos.P(11), Pos.Black, 2);
        Assert.Empty(Generator().GenerateSequences(board, Pos.White, Dice.Of(1, 2)));
    }

    [Fact]
    public void Без_легальных_ходов_первых_ходов_нет()
    {
        var board = Board.CreateEmpty()
            .WithPoint(Pos.P(13), Pos.White, 1)
            .WithPoint(Pos.P(12), Pos.Black, 2)
            .WithPoint(Pos.P(11), Pos.Black, 2);
        Assert.Empty(Generator().GenerateLegalMoves(board, Pos.White, Dice.Of(1, 2).Values()));
    }

    [Fact]
    public void Первые_ходы_не_содержат_повторов()
    {
        var board = Board.CreateEmpty().WithPoint(Pos.P(20), Pos.White, 4);
        var moves = Generator().GenerateLegalMoves(board, Pos.White, Dice.Of(2, 2).Values());
        Assert.Equal(moves.Distinct().Count(), moves.Count);
    }

    [Fact]
    public void В_начальной_позиции_бросок_3_и_1_допускает_ход_с_8_на_5()
    {
        var board = Pos.Rules().CreateInitialBoard();
        var moves = Generator().GenerateLegalMoves(board, Pos.White, Dice.Of(3, 1).Values());
        Assert.Contains(Move.Play(Pos.P(8), Pos.P(5), 3), moves);
    }

    [Fact]
    public void Генератор_без_правил_не_создаётся()
    {
        Assert.Throws<ArgumentNullException>(() => new ShortMoveGenerator(null!));
    }
}
