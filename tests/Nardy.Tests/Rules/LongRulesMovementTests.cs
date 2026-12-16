namespace Nardy.Tests;

public sealed class LongRulesMovementTests
{
    private readonly LongRules _rules = new();

    private static Board WithWhite(params (int Point, int Count)[] white)
    {
        var board = Board.CreateEmpty();
        foreach (var (point, count) in white)
        {
            board = board.WithPoint(Pos.P(point), Pos.White, count);
        }

        return board;
    }

    [Fact]
    public void Нельзя_ставить_шашку_на_пункт_занятый_одной_шашкой_противника()
    {
        var board = WithWhite((20, 1)).WithPoint(Pos.P(17), Pos.Black, 1);
        Assert.DoesNotContain(Move.Play(Pos.P(20), Pos.P(17), 3), _rules.GetStepMoves(board, Pos.White, 3));
    }

    [Fact]
    public void Одинокая_шашка_противника_не_бьётся_и_остаётся_на_месте()
    {
        var board = WithWhite((20, 1)).WithPoint(Pos.P(17), Pos.Black, 1);
        var after = board.ApplyMove(Move.Play(Pos.P(20), Pos.P(18), 2), Pos.White);
        Assert.Equal(1, after.GetCheckers(Pos.P(17), Pos.Black));
    }

    [Fact]
    public void Через_пункт_противника_можно_пройти_если_приземление_свободно()
    {
        var board = WithWhite((20, 1)).WithPoint(Pos.P(17), Pos.Black, 1);
        Assert.Contains(Move.Play(Pos.P(20), Pos.P(15), 5), _rules.GetStepMoves(board, Pos.White, 5));
    }

    [Fact]
    public void На_пункт_со_своими_шашками_ставить_можно()
    {
        var board = WithWhite((20, 1), (17, 3));
        Assert.Contains(Move.Play(Pos.P(20), Pos.P(17), 3), _rules.GetStepMoves(board, Pos.White, 3));
    }

    [Fact]
    public void Шаг_через_край_доски_без_полного_дома_запрещён()
    {
        var board = WithWhite((3, 1), (10, 1));
        Assert.DoesNotContain(_rules.GetStepMoves(board, Pos.White, 4), move => move.IsBearOff);
    }

    [Fact]
    public void Выбрасывание_точным_кубиком_разрешено_когда_все_шашки_в_доме()
    {
        var board = WithWhite((3, 1), (5, 1));
        Assert.Contains(Move.BearOff(Pos.P(3), 3), _rules.GetStepMoves(board, Pos.White, 3));
    }

    [Fact]
    public void Выбрасывание_с_большего_разрешено_если_дальше_нет_шашек()
    {
        var board = WithWhite((2, 1), (3, 1));
        Assert.Contains(Move.BearOff(Pos.P(3), 5), _rules.GetStepMoves(board, Pos.White, 5));
    }

    [Fact]
    public void Выбрасывание_с_большего_запрещено_если_есть_шашка_дальше()
    {
        var board = WithWhite((2, 1), (5, 1));
        Assert.DoesNotContain(Move.BearOff(Pos.P(2), 3), _rules.GetStepMoves(board, Pos.White, 3));
    }

    [Fact]
    public void Победа_это_пятнадцать_выброшенных_шашек()
    {
        var board = Board.CreateEmpty().WithHome(Pos.White, 15);
        Assert.True(_rules.HasWon(board, Pos.White));
    }

    [Fact]
    public void Четырнадцать_выброшенных_шашек_не_победа()
    {
        var board = WithWhite((1, 1)).WithHome(Pos.White, 14);
        Assert.False(_rules.HasWon(board, Pos.White));
    }

    [Fact]
    public void Проверка_шага_объясняет_отказ_при_занятом_противником_пункте()
    {
        var board = WithWhite((20, 1)).WithPoint(Pos.P(17), Pos.Black, 1);
        var result = _rules.ValidateStep(board, Pos.White, Move.Play(Pos.P(20), Pos.P(17), 3));
        Assert.Contains("занят шашкой соперника", result.Error);
    }
}
