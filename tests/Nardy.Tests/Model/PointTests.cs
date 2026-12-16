namespace Nardy.Tests;

public sealed class PointTests
{
    [Fact]
    public void Пункт_по_умолчанию_это_пункт_1()
    {
        Assert.Equal(1, default(Point).Number);
    }

    [Fact]
    public void Пункт_24_имеет_индекс_23()
    {
        Assert.Equal(23, Point.FromNumber(24).Index);
    }

    [Fact]
    public void Пункт_по_индексу_0_имеет_номер_1()
    {
        Assert.Equal(1, Point.FromIndex(0).Number);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(25)]
    [InlineData(-3)]
    public void Номер_вне_доски_возвращает_отказ(int number)
    {
        Assert.True(Point.TryFromNumber(number).IsFailure);
    }

    [Fact]
    public void Индекс_вне_доски_нарушает_инвариант()
    {
        Assert.Throws<DomainException>(() => Point.FromIndex(24));
    }

    [Fact]
    public void Пункты_с_одним_номером_равны()
    {
        Assert.Equal(Point.FromNumber(7), Point.FromNumber(7));
    }
}
