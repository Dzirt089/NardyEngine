namespace Nardy.Tests;

/// <summary>Пошаговая отмена хода в GameState (спека 37): по одному кубику, повторно, после конца хода и в длинных нардах.</summary>
public sealed class GameStateUndoTests
{
    private static Board TwoCheckerBoard() =>
        Board.CreateEmpty()
            .WithPoint(Point.FromNumber(24), PlayerColor.White, 1)
            .WithPoint(Point.FromNumber(12), PlayerColor.Black, 15);

    private static GameState FreshShort(Dice dice)
    {
        var state = new GameState(new ShortRules(), TwoCheckerBoard(), PlayerColor.White);
        Assert.True(state.Roll(dice).IsSuccess);
        return state;
    }

    private static (GameState State, Board Start, Board AfterFirst) PlayTwoSteps()
    {
        var state = FreshShort(Dice.Of(4, 6));
        var start = state.Board;
        var first = state.GetLegalMoves().First(move => move.Die == 4);
        Assert.True(state.ApplyMove(first).IsSuccess);
        var afterFirst = state.Board;
        var second = state.GetLegalMoves().First(move => move.Die == 6);
        Assert.True(state.ApplyMove(second).IsSuccess);
        return (state, start, afterFirst);
    }

    [Fact]
    public void Отмена_последнего_шага_возвращает_доску_после_первого_шага()
    {
        var (state, _, afterFirst) = PlayTwoSteps();

        state.UndoLastMove();

        Assert.Equal(afterFirst, state.Board);
    }

    [Fact]
    public void Отмена_последнего_шага_возвращает_его_кубик_и_очередь_человеку()
    {
        var (state, _, _) = PlayTwoSteps();

        state.UndoLastMove();

        Assert.Equal(new[] { 6 }, state.RemainingDice.ToArray());
        Assert.Equal(PlayerColor.White, state.CurrentPlayer);
        Assert.Equal(Dice.Of(4, 6), state.Dice);
    }

    [Fact]
    public void Повторная_отмена_возвращает_к_началу_хода()
    {
        var (state, start, _) = PlayTwoSteps();

        state.UndoLastMove();
        state.UndoLastMove();

        Assert.Equal(start, state.Board);
        Assert.Equal(2, state.RemainingDice.Count);
        Assert.False(state.CanUndoLastMove);
    }

    [Fact]
    public void Отмена_без_шагов_возвращает_отказ()
    {
        var state = FreshShort(Dice.Of(4, 6));

        Assert.True(state.UndoLastMove().IsFailure);
    }

    [Fact]
    public void Новый_бросок_очищает_историю_отмены()
    {
        var (state, _, _) = PlayTwoSteps();
        state.Roll(Dice.Of(1, 2));

        Assert.False(state.CanUndoLastMove);
    }

    [Fact]
    public void Пропуск_хода_нельзя_отменить()
    {
        var board = Board.CreateEmpty()
            .WithBar(PlayerColor.White, 1)
            .WithPoint(Point.FromNumber(19), PlayerColor.Black, 2)
            .WithPoint(Point.FromNumber(20), PlayerColor.Black, 2)
            .WithPoint(Point.FromNumber(21), PlayerColor.Black, 2)
            .WithPoint(Point.FromNumber(22), PlayerColor.Black, 2)
            .WithPoint(Point.FromNumber(23), PlayerColor.Black, 2)
            .WithPoint(Point.FromNumber(24), PlayerColor.Black, 2)
            .WithPoint(Point.FromNumber(1), PlayerColor.Black, 3);
        var state = new GameState(new ShortRules(), board, PlayerColor.White);
        Assert.True(state.Roll(Dice.Of(1, 2)).IsSuccess);
        Assert.Empty(state.GetLegalMoves());

        var passed = state.ApplyMove(Move.Pass());

        Assert.True(passed.IsSuccess);
        Assert.False(state.CanUndoLastMove);
    }

    [Fact]
    public void Отмена_шага_в_длинных_нардах_восстанавливает_доску_со_счётчиками_головы()
    {
        var rules = new LongRules();
        var start = rules.CreateInitialBoard();
        var state = new GameState(rules, start, PlayerColor.White);
        Assert.True(state.Roll(Dice.Of(6, 5)).IsSuccess);
        var move = state.GetLegalMoves()[0];
        Assert.True(state.ApplyMove(move).IsSuccess);

        state.UndoLastMove();

        Assert.Equal(start, state.Board);
    }
}
