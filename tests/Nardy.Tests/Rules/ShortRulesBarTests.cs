namespace Nardy.Tests;

/// <summary>Позиция 3 из NARDY_RULES.md: ввод с бара имеет приоритет.</summary>
public sealed class ShortRulesBarTests
{
    private static Board WhiteBarAndChecker() => Board.CreateEmpty()
        .WithBar(Pos.White, 1)
        .WithPoint(Pos.P(13), Pos.White, 1);

    [Fact]
    public void При_шашке_на_бару_допустим_только_ввод()
    {
        var moves = Pos.Rules().GetStepMoves(WhiteBarAndChecker(), Pos.White, 3);
        Assert.All(moves, move => Assert.True(move.IsBarEntry));
    }

    [Fact]
    public void Белые_вводят_шашку_кубиком_3_на_пункт_22()
    {
        var moves = Pos.Rules().GetStepMoves(WhiteBarAndChecker(), Pos.White, 3);
        Assert.Equal(Move.BarEntry(Pos.P(22), 3), Assert.Single(moves));
    }

    [Fact]
    public void Чёрные_вводят_шашку_кубиком_3_на_пункт_3()
    {
        var board = Board.CreateEmpty().WithBar(Pos.Black, 1);
        Assert.Equal(Move.BarEntry(Pos.P(3), 3), Assert.Single(Pos.Rules().GetStepMoves(board, Pos.Black, 3)));
    }

    [Fact]
    public void Ввод_в_закрытый_пункт_невозможен()
    {
        var board = WhiteBarAndChecker().WithPoint(Pos.P(22), Pos.Black, 2);
        Assert.Empty(Pos.Rules().GetStepMoves(board, Pos.White, 3));
    }

    [Fact]
    public void Ввод_на_пункт_с_одной_шашкой_противника_бьёт_её()
    {
        var board = WhiteBarAndChecker().WithPoint(Pos.P(22), Pos.Black, 1);
        var state = new GameState(Pos.Rules(), board, Pos.White);
        state.Roll(Dice.Of(3, 1));
        Assert.True(state.ApplyMove(Move.BarEntry(Pos.P(22), 3)).Captured);
    }

    [Fact]
    public void Ход_с_доски_при_шашке_на_баре_отклоняется_с_причиной()
    {
        var state = new GameState(Pos.Rules(), WhiteBarAndChecker(), Pos.White);
        state.Roll(Dice.Of(3, 1));
        Assert.Contains("бара", state.ApplyMove(Move.Play(Pos.P(13), Pos.P(10), 3)).Error);
    }

    [Fact]
    public void Отклонённый_ход_не_меняет_доску()
    {
        var board = WhiteBarAndChecker();
        var state = new GameState(Pos.Rules(), board, Pos.White);
        state.Roll(Dice.Of(3, 1));
        state.ApplyMove(Move.Play(Pos.P(13), Pos.P(10), 3));
        Assert.Equal(board, state.Board);
    }

    [Fact]
    public void Две_шашки_на_баре_вводятся_по_очереди_и_после_первого_ввода_остаётся_ввод()
    {
        var board = Board.CreateEmpty().WithBar(Pos.White, 2);
        var state = new GameState(Pos.Rules(), board, Pos.White);
        state.Roll(Dice.Of(3, 1));
        state.ApplyMove(Move.BarEntry(Pos.P(22), 3));
        Assert.Equal(Move.BarEntry(Pos.P(24), 1), Assert.Single(state.GetLegalMoves()));
    }

    [Fact]
    public void Ввод_невозможен_если_закрыты_пункты_входа_и_список_ходов_пуст()
    {
        var board = Board.CreateEmpty()
            .WithBar(Pos.White, 1)
            .WithPoint(Pos.P(22), Pos.Black, 2)
            .WithPoint(Pos.P(24), Pos.Black, 2);
        var state = new GameState(Pos.Rules(), board, Pos.White);
        state.Roll(Dice.Of(3, 1));
        Assert.Empty(state.GetLegalMoves());
    }
}
