namespace Nardy.Tests;

/// <summary>NARDY_RULES.md, длинные нарды: с головы за ход одна шашка; исключение — первый бросок 6-6, 4-4, 3-3.</summary>
public sealed class LongRulesHeadTests
{
    private readonly LongRules _rules = new();

    private Board Start() => _rules.CreateInitialBoard();

    private IReadOnlyList<Move> Legal(Board board, params int[] dice) =>
        _rules.MoveGenerator.GenerateLegalMoves(board, Pos.White, dice);

    /// <summary>Первый шаг первого броска дубля: единственный шаг с головы на значение кубика.</summary>
    private Board AfterFirstHeadStep(int value)
    {
        var first = Legal(Start(), value, value, value, value).Single(move => move.From == Pos.P(24));
        return Start().ApplyMove(first, Pos.White);
    }

    [Fact]
    public void Обычный_бросок_допускает_только_один_шаг_с_головы()
    {
        var first = Legal(Start(), 5, 3).First(move => move.From == Pos.P(24));
        var after = Start().ApplyMove(first, Pos.White);
        var rest = _rules.MoveGenerator.GenerateLegalMoves(after, Pos.White, new[] { first.Die == 5 ? 3 : 5 });
        Assert.DoesNotContain(rest, move => move.From == Pos.P(24));
    }

    [Fact]
    public void Обычный_бросок_позволяет_доиграть_второй_кубик_уже_снятой_с_головы_шашкой()
    {
        var after = Start().ApplyMove(Move.Play(Pos.P(24), Pos.P(19), 5).AsHeadStep(false), Pos.White);
        Assert.Contains(Move.Play(Pos.P(19), Pos.P(16), 3), Legal(after, 3));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(6)]
    public void Дубль_3_4_6_на_первом_броске_разрешает_второй_шаг_с_головы(int value)
    {
        var rest = Legal(AfterFirstHeadStep(value), value, value, value);
        Assert.Contains(rest, move => move.From == Pos.P(24));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(5)]
    public void Дубль_1_2_5_на_первом_броске_не_даёт_второго_шага_с_головы(int value)
    {
        var rest = Legal(AfterFirstHeadStep(value), value, value, value);
        Assert.DoesNotContain(rest, move => move.From == Pos.P(24));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(6)]
    public void После_двух_шагов_с_головы_третьего_нет_даже_на_исключительном_дубле(int value)
    {
        var secondStep = Legal(AfterFirstHeadStep(value), value, value, value).First(move => move.From == Pos.P(24));
        var after = AfterFirstHeadStep(value).ApplyMove(secondStep, Pos.White);
        Assert.DoesNotContain(Legal(after, value, value), move => move.From == Pos.P(24));
    }

    [Fact]
    public void Дубль_4_4_не_на_первом_броске_даёт_только_один_шаг_с_головы()
    {
        var board = Board.CreateEmpty()
            .WithPoint(Pos.P(24), Pos.White, 14)
            .WithPoint(Pos.P(20), Pos.White, 1)
            .WithPoint(Pos.P(12), Pos.Black, 15);
        var first = Legal(board, 4, 4, 4, 4).First(move => move.From == Pos.P(24));
        var rest = Legal(board.ApplyMove(first, Pos.White), 4, 4, 4);
        Assert.DoesNotContain(rest, move => move.From == Pos.P(24));
    }

    [Fact]
    public void Первый_ход_дублем_4_4_через_GameState_принимает_два_хода_с_головы_подряд()
    {
        var state = new GameState(_rules, Pos.White);
        state.Roll(Dice.Of(4, 4));
        state.ApplyMove(Move.Play(Pos.P(24), Pos.P(20), 4));
        Assert.True(state.ApplyMove(Move.Play(Pos.P(24), Pos.P(20), 4)).IsSuccess);
    }

    [Fact]
    public void Первый_ход_дублем_5_5_через_GameState_отклоняет_второй_ход_с_головы()
    {
        var state = new GameState(_rules, Pos.White);
        state.Roll(Dice.Of(5, 5));
        state.ApplyMove(Move.Play(Pos.P(24), Pos.P(19), 5));
        Assert.False(state.ApplyMove(Move.Play(Pos.P(24), Pos.P(19), 5)).IsSuccess);
    }

    [Fact]
    public void Чёрные_тоже_получают_исключение_на_своём_первом_дубле()
    {
        var black = _rules.MoveGenerator.GenerateLegalMoves(Start(), Pos.Black, new[] { 6, 6, 6, 6 })
            .Single(move => move.From == Pos.P(12));
        var after = Start().ApplyMove(black, Pos.Black);
        var rest = _rules.MoveGenerator.GenerateLegalMoves(after, Pos.Black, new[] { 6, 6, 6 });
        Assert.Contains(rest, move => move.From == Pos.P(12));
    }

    [Fact]
    public void Счётчик_шагов_с_головы_обнуляется_когда_соперник_пасует()
    {
        var after = Start()
            .ApplyMove(Move.Play(Pos.P(24), Pos.P(20), 4).AsHeadStep(true), Pos.White)
            .ApplyMove(Move.Pass(), Pos.Black);
        Assert.Equal(0, after.HeadStepsTaken(Pos.White));
    }

    [Fact]
    public void Право_на_второй_шаг_с_головы_пропадает_когда_соперник_ходит()
    {
        var after = Start()
            .ApplyMove(Move.Play(Pos.P(24), Pos.P(20), 4).AsHeadStep(true), Pos.White)
            .ApplyMove(Move.Play(Pos.P(12), Pos.P(8), 4).AsHeadStep(false), Pos.Black);
        Assert.False(after.ExtraHeadStepGranted(Pos.White));
    }

    [Fact]
    public void Шаг_с_головы_увеличивает_счётчик_на_единицу()
    {
        var after = Start().ApplyMove(Move.Play(Pos.P(24), Pos.P(20), 4).AsHeadStep(false), Pos.White);
        Assert.Equal(1, after.HeadStepsTaken(Pos.White));
    }

    [Fact]
    public void Шаг_в_коротких_нардах_счётчики_головы_не_трогает()
    {
        var shortRules = new ShortRules();
        var step = shortRules.GetStepMoves(shortRules.CreateInitialBoard(), Pos.White, 3)[0];
        var after = shortRules.CreateInitialBoard().ApplyMove(step, Pos.White);
        Assert.Equal(0, after.HeadStepsTaken(Pos.White));
    }

    [Fact]
    public void Ходы_равны_без_учёта_служебных_признаков_головы()
    {
        Assert.Equal(Move.Play(Pos.P(24), Pos.P(20), 4), Move.Play(Pos.P(24), Pos.P(20), 4).AsHeadStep(true));
    }
}
