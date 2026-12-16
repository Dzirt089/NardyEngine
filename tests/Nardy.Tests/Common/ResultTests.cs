namespace Nardy.Tests;

public sealed class ResultTests
{
    [Fact]
    public void Успешный_результат_не_содержит_ошибки()
    {
        Assert.Equal(string.Empty, Result.Ok().Error);
    }

    [Fact]
    public void Отказ_хранит_причину()
    {
        Assert.Equal("Причина", Result.Fail("Причина").Error);
    }

    [Fact]
    public void Отказ_с_пустой_причиной_запрещён()
    {
        Assert.Throws<ArgumentException>(() => Result.Fail(" "));
    }

    [Fact]
    public void Результат_по_умолчанию_считается_неуспехом()
    {
        Assert.True(default(Result).IsFailure);
    }

    [Fact]
    public void Результат_со_значением_возвращает_значение()
    {
        Assert.Equal(42, Result<int>.Ok(42).Value);
    }

    [Fact]
    public void Чтение_значения_отказа_нарушает_инвариант()
    {
        Assert.Throws<DomainException>(() => Result<int>.Fail("нет").Value);
    }

    [Fact]
    public void Результат_со_значением_по_умолчанию_считается_неуспехом()
    {
        Assert.True(default(Result<int>).IsFailure);
    }
}
