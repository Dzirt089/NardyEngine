namespace Nardy.Tests;

public sealed class MoveTests
{
    [Fact]
    public void Ход_по_умолчанию_это_Move_None()
    {
        Assert.True(default(Move).IsNone);
    }

    [Fact]
    public void Move_None_не_является_пропуском()
    {
        Assert.False(Move.None.IsPass);
    }

    [Fact]
    public void Пропуск_помечен_как_пропуск()
    {
        Assert.True(Move.Pass().IsPass);
    }

    [Fact]
    public void Пропуск_не_является_значением_Move_None()
    {
        Assert.False(Move.Pass().IsNone);
    }

    [Fact]
    public void Ввод_с_бара_помечен_как_ввод()
    {
        Assert.True(Move.BarEntry(Pos.P(20), 5).IsBarEntry);
    }

    [Fact]
    public void Выбрасывание_помечено_как_выбрасывание()
    {
        Assert.True(Move.BearOff(Pos.P(3), 3).IsBearOff);
    }

    [Fact]
    public void Обычный_ход_запоминает_кубик()
    {
        Assert.Equal(3, Move.Play(Pos.P(13), Pos.P(10), 3).Die);
    }

    [Fact]
    public void Обычный_ход_не_помечен_как_ввод_или_выбрасывание()
    {
        var move = Move.Play(Pos.P(13), Pos.P(10), 3);
        Assert.False(move.IsBarEntry || move.IsBearOff);
    }

    [Fact]
    public void Ход_с_кубиком_7_нарушает_инвариант()
    {
        Assert.Throws<DomainException>(() => Move.Play(Pos.P(13), Pos.P(6), 7));
    }

    [Fact]
    public void Одинаковые_ходы_равны()
    {
        Assert.Equal(Move.Play(Pos.P(13), Pos.P(10), 3), Move.Play(Pos.P(13), Pos.P(10), 3));
    }
}
