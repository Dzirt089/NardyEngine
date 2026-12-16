namespace Nardy.Tests;

public sealed class ShortRulesStartTests
{
    private static readonly Board Start = Pos.Rules().CreateInitialBoard();

    [Fact]
    public void Правила_относятся_к_коротким_нардам()
    {
        Assert.Same(NardyVariant.Short, Pos.Rules().Variant);
    }

    [Fact]
    public void У_белых_в_начале_пятнадцать_шашек()
    {
        Assert.Equal(15, Start.TotalCheckers(Pos.White));
    }

    [Fact]
    public void У_чёрных_в_начале_пятнадцать_шашек()
    {
        Assert.Equal(15, Start.TotalCheckers(Pos.Black));
    }

    [Theory]
    [InlineData(24, 2)]
    [InlineData(13, 5)]
    [InlineData(8, 3)]
    [InlineData(6, 5)]
    public void Стартовая_расстановка_белых_соответствует_спецификации(int number, int count)
    {
        Assert.Equal(count, Start.GetCheckers(Pos.P(number), Pos.White));
    }

    [Theory]
    [InlineData(1, 2)]
    [InlineData(12, 5)]
    [InlineData(17, 3)]
    [InlineData(19, 5)]
    public void Стартовая_расстановка_чёрных_зеркальна(int number, int count)
    {
        Assert.Equal(count, Start.GetCheckers(Pos.P(number), Pos.Black));
    }

    [Fact]
    public void На_старте_бары_пусты()
    {
        Assert.Equal(0, Start.BarCount(Pos.White) + Start.BarCount(Pos.Black));
    }

    [Fact]
    public void На_старте_дома_пусты()
    {
        Assert.Equal(0, Start.HomeCount(Pos.White) + Start.HomeCount(Pos.Black));
    }

    [Fact]
    public void Стартовые_доски_двух_вызовов_равны()
    {
        Assert.Equal(Start, Pos.Rules().CreateInitialBoard());
    }

    [Fact]
    public void На_старте_ни_у_одной_стороны_нет_победы()
    {
        Assert.False(Pos.Rules().HasWon(Start, Pos.White));
    }
}
