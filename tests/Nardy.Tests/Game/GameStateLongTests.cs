namespace Nardy.Tests;

/// <summary>GameState работает с любыми правилами одинаково: здесь — партия длинных нард без ветвлений по варианту.</summary>
public sealed class GameStateLongTests
{
    private readonly LongRules _rules = new();

    [Fact]
    public void Партия_длинных_нард_начинается_со_стартовой_расстановки_правил()
    {
        var state = new GameState(_rules, Pos.White);
        Assert.Equal(_rules.CreateInitialBoard(), state.Board);
    }

    [Fact]
    public void Первый_бросок_3_2_даёт_ходы_с_головы_на_оба_кубика()
    {
        var state = new GameState(_rules, Pos.White);
        state.Roll(Dice.Of(3, 2));
        Assert.Equal(2, state.GetLegalMoves().Count);
    }

    [Fact]
    public void Ход_не_из_списка_легальных_отклоняется_с_объяснением_правил_длинных_нард()
    {
        var state = new GameState(_rules, Pos.White);
        state.Roll(Dice.Of(3, 2));
        var result = state.ApplyMove(Move.Play(Pos.P(23), Pos.P(20), 3));
        Assert.Contains("нет шашки", result.Error);
    }

    [Fact]
    public void Ход_с_головы_применяется_и_счётчик_головы_растёт()
    {
        var state = new GameState(_rules, Pos.White);
        state.Roll(Dice.Of(3, 2));
        state.ApplyMove(Move.Play(Pos.P(24), Pos.P(21), 3));
        Assert.Equal(1, state.Board.HeadStepsTaken(Pos.White));
    }
}
