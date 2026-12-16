namespace Nardy.Tests;

public sealed class MixedMoveSelectorTests
{
    private const int Seed = 11;

    private static readonly Board AnyBoard = Board.CreateEmpty();
    private static readonly int[] AnyDice = [1];

    private sealed class FixedSelector(Move move) : IMoveSelector
    {
        public Move SelectMove(Board board, IReadOnlyList<int> remainingDice, PlayerColor player) => move;
    }

    private static MixedMoveSelector Mixed(int percent) =>
        new(new FixedSelector(Move.Pass()), new FixedSelector(Move.None), percent, new Random(Seed));

    [Fact]
    public void При_ста_процентах_всегда_выбирается_случайный_селектор()
    {
        Assert.True(Mixed(100).SelectMove(AnyBoard, AnyDice, Pos.White).IsPass);
    }

    [Fact]
    public void При_нуле_процентов_всегда_выбирается_сильный_селектор()
    {
        Assert.True(Mixed(0).SelectMove(AnyBoard, AnyDice, Pos.White).IsNone);
    }

    [Fact]
    public void При_60_процентах_доля_случайных_ходов_близка_к_60_на_фиксированном_seed()
    {
        // Границы — три стандартных отклонения биномиального распределения для 1000 бросков: 600 ± 3 * 15,5.
        var selector = Mixed(60);
        var random = Enumerable.Range(0, 1000).Count(_ => selector.SelectMove(AnyBoard, AnyDice, Pos.White).IsPass);
        Assert.InRange(random, 553, 647);
    }

    [Fact]
    public void Доля_больше_ста_процентов_запрещена()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Mixed(101));
    }

    [Fact]
    public void Отрицательная_доля_запрещена()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Mixed(-1));
    }
}
