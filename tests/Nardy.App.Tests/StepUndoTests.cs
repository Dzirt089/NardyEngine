using Nardy.App.Tests.Support;
using Nardy.App.ViewModels;

namespace Nardy.App.Tests;

/// <summary>Отмена хода по одному кубику в модели представления (спека 37).</summary>
public sealed class StepUndoTests
{
    private static Board TwoCheckerBoard() =>
        Board.CreateEmpty()
            .WithPoint(Point.FromNumber(24), PlayerColor.White, 1)
            .WithPoint(Point.FromNumber(12), PlayerColor.Black, 15);

    private static ViewModelFixture Fixture()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, forceHumanColor: PlayerColor.White);
        fixture.ViewModel.SelectedLevel = fixture.ViewModel.Levels[0];
        fixture.ViewModel.LoadPosition(TwoCheckerBoard(), PlayerColor.White, Dice.Of(4, 6));
        return fixture;
    }

    private static Board PlayFirstStep(ViewModelFixture fixture)
    {
        var move = fixture.ViewModel.Game.GetLegalMoves().First(m => m.Die == 4);
        Assert.True(fixture.ViewModel.PlayMove(move).IsSuccess);
        return fixture.ViewModel.Game.Board;
    }

    [Fact]
    public void Отмена_после_двух_шагов_откатывает_только_последний()
    {
        var fixture = Fixture();
        var afterFirst = PlayFirstStep(fixture);
        var second = fixture.ViewModel.Game.GetLegalMoves().First(m => m.Die == 6);
        Assert.True(fixture.ViewModel.PlayMove(second).IsSuccess);

        fixture.ViewModel.Undo();

        Assert.Equal(afterFirst, fixture.ViewModel.Game.Board);
    }

    [Fact]
    public void Отмена_после_двух_шагов_возвращает_один_кубик()
    {
        var fixture = Fixture();
        PlayFirstStep(fixture);
        fixture.ViewModel.PlayMove(fixture.ViewModel.Game.GetLegalMoves().First(m => m.Die == 6));

        fixture.ViewModel.Undo();

        Assert.Equal(new[] { 6 }, fixture.ViewModel.Game.RemainingDice.ToArray());
        Assert.Equal(PlayerColor.White, fixture.ViewModel.Game.CurrentPlayer);
    }

    [Fact]
    public void Повторная_отмена_откатывает_первый_шаг()
    {
        var fixture = Fixture();
        var start = fixture.ViewModel.Game.Board;
        PlayFirstStep(fixture);
        fixture.ViewModel.PlayMove(fixture.ViewModel.Game.GetLegalMoves().First(m => m.Die == 6));

        fixture.ViewModel.Undo();
        fixture.ViewModel.Undo();

        Assert.Equal(start, fixture.ViewModel.Game.Board);
        Assert.Equal(2, fixture.ViewModel.Game.RemainingDice.Count);
        Assert.False(fixture.ViewModel.CanUndo);
    }

    [Fact]
    public void Отмена_последнего_шага_возвращает_подсветку_первого_шага()
    {
        var fixture = Fixture();
        PlayFirstStep(fixture);
        var firstHighlight = fixture.ViewModel.Board.LastMovePoints.ToArray();
        fixture.ViewModel.PlayMove(fixture.ViewModel.Game.GetLegalMoves().First(m => m.Die == 6));

        fixture.ViewModel.Undo();

        Assert.Equal(firstHighlight, fixture.ViewModel.Board.LastMovePoints.ToArray());
    }

    [Fact]
    public void Отмена_последнего_шага_уменьшает_счётчик_ходов_на_один()
    {
        var fixture = Fixture();
        PlayFirstStep(fixture);
        fixture.ViewModel.PlayMove(fixture.ViewModel.Game.GetLegalMoves().First(m => m.Die == 6));

        fixture.ViewModel.Undo();

        Assert.Equal("1", fixture.ViewModel.StatsMovesText);
    }

    [Fact]
    public void Отмена_последнего_шага_после_конца_хода_снимает_ожидание_подтверждения()
    {
        var fixture = Fixture();
        PlayFirstStep(fixture);
        fixture.ViewModel.PlayMove(fixture.ViewModel.Game.GetLegalMoves().First(m => m.Die == 6));
        Assert.True(fixture.ViewModel.CanEndTurn);

        fixture.ViewModel.Undo();

        Assert.False(fixture.ViewModel.CanEndTurn);
        Assert.True(fixture.ViewModel.IsHumanTurnActive);
    }

    [Fact]
    public void Отмена_шага_в_длинных_нардах_возвращает_позицию()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, forceHumanColor: PlayerColor.White);
        fixture.ViewModel.SelectedVariant = fixture.ViewModel.Variants.First(option => option.Variant == NardyVariant.Long);
        var start = new LongRules().CreateInitialBoard();
        fixture.ViewModel.LoadPosition(start, PlayerColor.White, Dice.Of(6, 5));
        var move = fixture.ViewModel.Game.GetLegalMoves()[0];
        Assert.True(fixture.ViewModel.PlayMove(move).IsSuccess);

        fixture.ViewModel.Undo();

        Assert.Equal(start, fixture.ViewModel.Game.Board);
    }
}
