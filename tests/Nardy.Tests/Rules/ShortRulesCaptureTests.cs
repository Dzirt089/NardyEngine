namespace Nardy.Tests;

/// <summary>Позиция 1 из NARDY_RULES.md: взятие в коротких нардах.</summary>
public sealed class ShortRulesCaptureTests
{
    private static Board WhiteOn13BlotOn10() => Board.CreateEmpty()
        .WithPoint(Pos.P(13), Pos.White, 1)
        .WithPoint(Pos.P(10), Pos.Black, 1);

    [Fact]
    public void Ход_на_пункт_с_одной_шашкой_противника_разрешён()
    {
        var moves = Pos.Rules().GetStepMoves(WhiteOn13BlotOn10(), Pos.White, 3);
        Assert.Contains(Move.Play(Pos.P(13), Pos.P(10), 3), moves);
    }

    [Fact]
    public void Побитая_шашка_противника_уходит_на_бар()
    {
        var after = WhiteOn13BlotOn10().ApplyMove(Move.Play(Pos.P(13), Pos.P(10), 3), Pos.White);
        Assert.Equal(1, after.BarCount(Pos.Black));
    }

    [Fact]
    public void После_взятия_пункт_принадлежит_побившему()
    {
        var after = WhiteOn13BlotOn10().ApplyMove(Move.Play(Pos.P(13), Pos.P(10), 3), Pos.White);
        Assert.Equal<PlayerColor?>(PlayerColor.White, after.GetOwner(Pos.P(10)));
    }

    [Fact]
    public void Результат_хода_сообщает_о_взятии()
    {
        var state = new GameState(Pos.Rules(), WhiteOn13BlotOn10(), Pos.White);
        state.Roll(Dice.Of(3, 1));
        Assert.True(state.ApplyMove(Move.Play(Pos.P(13), Pos.P(10), 3)).Captured);
    }

    [Fact]
    public void Обычный_ход_не_сообщает_о_взятии()
    {
        var state = new GameState(Pos.Rules(), WhiteOn13BlotOn10(), Pos.White);
        state.Roll(Dice.Of(3, 1));
        Assert.False(state.ApplyMove(Move.Play(Pos.P(13), Pos.P(12), 1)).Captured);
    }

    [Fact]
    public void Чёрные_тоже_берут_одиночную_шашку_белых()
    {
        var board = Board.CreateEmpty()
            .WithPoint(Pos.P(10), Pos.Black, 1)
            .WithPoint(Pos.P(13), Pos.White, 1);
        Assert.Contains(Move.Play(Pos.P(10), Pos.P(13), 3), Pos.Rules().GetStepMoves(board, Pos.Black, 3));
    }
}
