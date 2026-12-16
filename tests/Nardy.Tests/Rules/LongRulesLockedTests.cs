namespace Nardy.Tests;

/// <summary>NARDY_RULES.md, длинные нарды: «если все 6 пунктов перед шашкой заняты, она заперта».</summary>
public sealed class LongRulesLockedTests
{
    private readonly LongRules _rules = new();

    /// <summary>Белая шашка на пункте 20, шесть чёрных шашек на пунктах 19..14 (кроме <paramref name="freePoint"/>).</summary>
    private static Board LockedPosition(int? freePoint = null)
    {
        var board = Board.CreateEmpty().WithPoint(Pos.P(20), Pos.White, 1);
        for (var point = 14; point <= 19; point++)
        {
            if (point != freePoint)
            {
                board = board.WithPoint(Pos.P(point), Pos.Black, 1);
            }
        }

        return board;
    }

    private IEnumerable<Move> AllSteps(Board board) =>
        Enumerable.Range(1, 6).SelectMany(die => _rules.GetStepMoves(board, Pos.White, die));

    [Fact]
    public void Шашка_с_шестью_занятыми_пунктами_впереди_не_имеет_ходов()
    {
        Assert.Empty(AllSteps(LockedPosition()));
    }

    [Fact]
    public void Если_один_пункт_впереди_свободен_шашка_ходит_на_него()
    {
        Assert.Contains(Move.Play(Pos.P(20), Pos.P(15), 5), AllSteps(LockedPosition(freePoint: 15)));
    }

    [Fact]
    public void Запертая_шашка_делает_ход_пропуском_и_очередь_переходит_к_сопернику()
    {
        var state = new GameState(_rules, LockedPosition(), Pos.White);
        state.Roll(Dice.Of(2, 5));
        state.ApplyMove(Move.Pass());
        Assert.Same(PlayerColor.Black, state.CurrentPlayer);
    }

    [Fact]
    public void Пропуск_при_запертой_шашке_принимается_игрой()
    {
        var state = new GameState(_rules, LockedPosition(), Pos.White);
        state.Roll(Dice.Of(2, 5));
        Assert.True(state.ApplyMove(Move.Pass()).IsSuccess);
    }

    [Fact]
    public void Эвристика_считает_запертую_шашку_ущербом_для_владельца()
    {
        var evaluator = new LongHeuristicEvaluator();
        var locked = evaluator.Evaluate(LockedPosition(), Pos.White);
        var free = evaluator.Evaluate(LockedPosition(freePoint: 15), Pos.White);
        Assert.True(locked < free);
    }
}
