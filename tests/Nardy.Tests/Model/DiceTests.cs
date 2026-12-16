namespace Nardy.Tests;

public sealed class DiceTests
{
    private const int Seed = 12345;

    [Fact]
    public void Одинаковые_значения_образуют_дубль()
    {
        Assert.True(Dice.Of(4, 4).IsDouble);
    }

    [Fact]
    public void Разные_значения_не_образуют_дубль()
    {
        Assert.False(Dice.Of(4, 3).IsDouble);
    }

    [Fact]
    public void Дубль_даёт_четыре_значения()
    {
        Assert.Equal(4, Dice.Of(2, 2).Values().Count);
    }

    [Fact]
    public void Обычный_бросок_даёт_два_значения()
    {
        Assert.Equal(2, Dice.Of(2, 5).Values().Count);
    }

    [Theory]
    [InlineData(0, 3)]
    [InlineData(3, 7)]
    [InlineData(-1, 1)]
    public void Значения_вне_диапазона_возвращают_отказ(int first, int second)
    {
        Assert.True(Dice.TryCreate(first, second).IsFailure);
    }

    [Fact]
    public void Создание_кубиков_со_значением_7_нарушает_инвариант()
    {
        Assert.Throws<DomainException>(() => Dice.Of(7, 1));
    }

    [Fact]
    public void Бросок_с_одним_seed_воспроизводим()
    {
        Assert.Equal(Dice.Roll(new Random(Seed)), Dice.Roll(new Random(Seed)));
    }

    [Fact]
    public void Все_значения_тысячи_бросков_лежат_в_диапазоне_1_6()
    {
        var random = new Random(Seed);
        var rolls = Enumerable.Range(0, 1000).Select(_ => Dice.Roll(random)).ToList();
        Assert.All(rolls, dice => Assert.True(dice.IsValid));
    }

    [Fact]
    public void Бросок_без_генератора_запрещён()
    {
        Assert.Throws<ArgumentNullException>(() => Dice.Roll(null!));
    }

    [Fact]
    public void Кубики_по_умолчанию_невалидны()
    {
        Assert.False(default(Dice).IsValid);
    }
}
