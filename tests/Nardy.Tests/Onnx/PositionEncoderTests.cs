namespace Nardy.Tests;

public sealed class PositionEncoderTests
{
    private static float[] StartFor(PlayerColor mover) => PositionEncoder.Encode(Fixtures.Start(), mover);

    [Fact]
    public void Вектор_содержит_198_признаков()
    {
        Assert.Equal(198, StartFor(Pos.White).Length);
    }

    [Fact]
    public void Две_шашки_на_голове_кодируются_двумя_единицами()
    {
        Assert.Equal(new[] { 1f, 1f, 0f, 0f }, StartFor(Pos.White)[92..96]);
    }

    [Fact]
    public void Пять_шашек_на_пункте_кодируются_полным_набором_единиц()
    {
        Assert.Equal(new[] { 1f, 1f, 1f, 1f }, StartFor(Pos.White)[48..52]);
    }

    [Fact]
    public void Шесть_шашек_дают_четвёртый_признак_полтора()
    {
        var board = Board.CreateEmpty().WithPoint(Pos.P(13), Pos.White, 6);
        Assert.Equal(1.5f, PositionEncoder.Encode(board, Pos.White)[51]);
    }

    [Fact]
    public void Одна_шашка_кодируется_только_первым_признаком()
    {
        var board = Board.CreateEmpty().WithPoint(Pos.P(13), Pos.White, 1);
        Assert.Equal(new[] { 1f, 0f, 0f, 0f }, PositionEncoder.Encode(board, Pos.White)[48..52]);
    }

    [Fact]
    public void Шашки_соперника_пишутся_во_второй_блок()
    {
        Assert.Equal(new[] { 1f, 1f, 0f, 0f }, StartFor(Pos.White)[(96 + 92)..(96 + 96)]);
    }

    [Fact]
    public void Шашка_на_баре_ходящего_кодируется_половиной()
    {
        var board = Board.CreateEmpty().WithBar(Pos.White, 1);
        Assert.Equal(0.5f, PositionEncoder.Encode(board, Pos.White)[192]);
    }

    [Fact]
    public void Шашка_на_баре_соперника_пишется_в_свой_признак()
    {
        var board = Board.CreateEmpty().WithBar(Pos.Black, 2);
        Assert.Equal(1f, PositionEncoder.Encode(board, Pos.White)[193]);
    }

    [Fact]
    public void Три_выброшенные_шашки_кодируются_одной_пятой()
    {
        var board = Board.CreateEmpty().WithHome(Pos.White, 3);
        Assert.Equal(0.2f, PositionEncoder.Encode(board, Pos.White)[194], 6);
    }

    [Fact]
    public void Выброшенные_шашки_соперника_пишутся_в_свой_признак()
    {
        var board = Board.CreateEmpty().WithHome(Pos.Black, 15);
        Assert.Equal(1f, PositionEncoder.Encode(board, Pos.White)[195]);
    }

    [Fact]
    public void Признак_хода_ходящего_равен_единице()
    {
        Assert.Equal(1f, StartFor(Pos.White)[196]);
    }

    [Fact]
    public void Признак_хода_соперника_равен_нулю()
    {
        Assert.Equal(0f, StartFor(Pos.White)[197]);
    }

    [Fact]
    public void Начальная_позиция_симметрична_для_белых_и_чёрных()
    {
        Assert.Equal(StartFor(Pos.White), StartFor(Pos.Black));
    }

    [Fact]
    public void Свой_пункт_чёрных_считается_от_их_дома()
    {
        var board = Board.CreateEmpty().WithPoint(Pos.P(24), Pos.Black, 1);
        Assert.Equal(1f, PositionEncoder.Encode(board, Pos.Black)[0]);
    }

    [Fact]
    public void Пустая_доска_кодируется_нулями_кроме_признака_хода()
    {
        var sum = PositionEncoder.Encode(Board.CreateEmpty(), Pos.White).Sum();
        Assert.Equal(1f, sum);
    }

    [Fact]
    public void Кодировщик_без_позиции_запрещён()
    {
        Assert.Throws<ArgumentNullException>(() => PositionEncoder.Encode(null!, Pos.White));
    }

    [Fact]
    public void Кодировщик_без_игрока_запрещён()
    {
        Assert.Throws<ArgumentNullException>(() => PositionEncoder.Encode(Board.CreateEmpty(), null!));
    }
}
