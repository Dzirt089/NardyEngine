namespace Nardy.Tests;

public sealed class EnumerationTests
{
    [Fact]
    public void Поиск_цвета_по_идентификатору_находит_белых()
    {
        Assert.Same(PlayerColor.White, Enumeration.FromId<PlayerColor>(1).Value);
    }

    [Fact]
    public void Поиск_цвета_по_имени_не_зависит_от_регистра()
    {
        Assert.Same(PlayerColor.Black, Enumeration.FromName<PlayerColor>("black").Value);
    }

    [Fact]
    public void Поиск_по_неизвестному_идентификатору_возвращает_отказ()
    {
        Assert.True(Enumeration.FromId<PlayerColor>(99).IsFailure);
    }

    [Fact]
    public void Поиск_по_неизвестному_имени_возвращает_отказ_на_русском()
    {
        Assert.Contains("не найдено", Enumeration.FromName<NardyVariant>("Unknown").Error);
    }

    [Fact]
    public void Поиск_по_пустому_имени_возвращает_отказ()
    {
        Assert.True(Enumeration.FromName<GameStatus>(" ").IsFailure);
    }

    [Fact]
    public void Все_значения_статуса_партии_перечислены()
    {
        Assert.Equal(3, Enumeration.GetAll<GameStatus>().Count);
    }

    [Fact]
    public void Все_значения_варианта_нард_перечислены()
    {
        Assert.Equal(2, Enumeration.GetAll<NardyVariant>().Count);
    }

    [Fact]
    public void Значения_с_одним_идентификатором_одного_типа_равны()
    {
        Assert.Equal(PlayerColor.White, Enumeration.FromId<PlayerColor>(1).Value);
    }

    [Fact]
    public void Значения_разных_типов_с_одним_идентификатором_не_равны()
    {
        Assert.False(PlayerColor.White.Equals(NardyVariant.Short));
    }

    [Fact]
    public void Строковое_представление_значения_равно_его_имени()
    {
        Assert.Equal("Short", NardyVariant.Short.ToString());
    }
}
