namespace Nardy.Tests;

/// <summary>NARDY_RULES.md, длинные нарды: «запрещено строить блок из 6 пунктов, если впереди нет шашки противника».</summary>
public sealed class LongRulesBlockTests
{
    private readonly LongRules _rules = new();

    /// <summary>Белые: два на 11 и по одной на 10, 9, 8, 7; шаг 11→6 кубиком 5 замкнул бы блок 6..11.</summary>
    private static Board FiveInRow(Board opponents)
    {
        var board = opponents;
        board = board.WithPoint(Pos.P(11), Pos.White, 2);
        foreach (var point in new[] { 10, 9, 8, 7 })
        {
            board = board.WithPoint(Pos.P(point), Pos.White, 1);
        }

        return board;
    }

    private static Board OpponentOnlyOnHead() =>
        Board.CreateEmpty().WithPoint(Pos.P(12), Pos.Black, 15);

    private static Board OpponentAhead() =>
        Board.CreateEmpty().WithPoint(Pos.P(12), Pos.Black, 14).WithPoint(Pos.P(3), Pos.Black, 1);

    [Fact]
    public void Шестой_пункт_подряд_без_шашки_противника_впереди_запрещён()
    {
        var steps = _rules.GetStepMoves(FiveInRow(OpponentOnlyOnHead()), Pos.White, 5);
        Assert.DoesNotContain(Move.Play(Pos.P(11), Pos.P(6), 5), steps);
    }

    [Fact]
    public void Шестой_пункт_подряд_разрешён_если_впереди_стоит_шашка_противника()
    {
        var steps = _rules.GetStepMoves(FiveInRow(OpponentAhead()), Pos.White, 5);
        Assert.Contains(Move.Play(Pos.P(11), Pos.P(6), 5), steps);
    }

    [Fact]
    public void Пять_пунктов_подряд_строить_можно()
    {
        var board = OpponentOnlyOnHead()
            .WithPoint(Pos.P(10), Pos.White, 2)
            .WithPoint(Pos.P(9), Pos.White, 1)
            .WithPoint(Pos.P(8), Pos.White, 1)
            .WithPoint(Pos.P(7), Pos.White, 1);
        Assert.Contains(Move.Play(Pos.P(10), Pos.P(6), 4), _rules.GetStepMoves(board, Pos.White, 4));
    }

    [Fact]
    public void Выброшенная_шашка_противника_считается_стоящей_впереди()
    {
        var opponents = Board.CreateEmpty().WithPoint(Pos.P(12), Pos.Black, 14).WithHome(Pos.Black, 1);
        var board = FiveInRow(opponents);
        Assert.Contains(Move.Play(Pos.P(11), Pos.P(6), 5), _rules.GetStepMoves(board, Pos.White, 5));
    }

    [Fact]
    public void Шаг_который_освобождает_пункт_блока_не_считается_построением_блока()
    {
        var board = OpponentOnlyOnHead()
            .WithPoint(Pos.P(11), Pos.White, 1)
            .WithPoint(Pos.P(10), Pos.White, 1)
            .WithPoint(Pos.P(9), Pos.White, 1)
            .WithPoint(Pos.P(8), Pos.White, 1)
            .WithPoint(Pos.P(7), Pos.White, 1)
            .WithPoint(Pos.P(6), Pos.White, 1);
        Assert.Contains(Move.Play(Pos.P(6), Pos.P(5), 1), _rules.GetStepMoves(board, Pos.White, 1));
    }

    [Fact]
    public void Проверка_шага_объясняет_запрет_блока()
    {
        var result = _rules.ValidateStep(
            FiveInRow(OpponentOnlyOnHead()), Pos.White, Move.Play(Pos.P(11), Pos.P(6), 5));
        Assert.Contains("блок из шести", result.Error);
    }
}
