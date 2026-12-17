using Nardy.App.Services;

namespace Nardy.App.Tests;

public sealed class StatisticsTests
{
    [Fact]
    public void Короткие_нарды_на_старте_дают_по_167_пипсов()
    {
        var board = new ShortRules(closedPointBlocksPassage: false).CreateInitialBoard();

        Assert.Equal(167, GameStatistics.PipCount(board, PlayerColor.White, NardyVariant.Short));
        Assert.Equal(167, GameStatistics.PipCount(board, PlayerColor.Black, NardyVariant.Short));
    }

    [Fact]
    public void Короткие_нарды_на_старте_по_5_шашек_в_домашней_зоне()
    {
        var board = new ShortRules(closedPointBlocksPassage: false).CreateInitialBoard();

        Assert.Equal(5, GameStatistics.HouseCount(board, PlayerColor.White, NardyVariant.Short));
        Assert.Equal(5, GameStatistics.HouseCount(board, PlayerColor.Black, NardyVariant.Short));
    }

    [Fact]
    public void Длинные_нарды_на_старте_дают_по_360_пипсов_и_0_в_доме()
    {
        var board = new LongRules().CreateInitialBoard();

        Assert.Equal(360, GameStatistics.PipCount(board, PlayerColor.White, NardyVariant.Long));
        Assert.Equal(360, GameStatistics.PipCount(board, PlayerColor.Black, NardyVariant.Long));
        Assert.Equal(0, GameStatistics.HouseCount(board, PlayerColor.White, NardyVariant.Long));
        Assert.Equal(0, GameStatistics.HouseCount(board, PlayerColor.Black, NardyVariant.Long));
    }

    [Fact]
    public void Шашка_на_баре_даёт_25_пипсов_обоим_цветам()
    {
        var board = Board.CreateEmpty().WithBar(PlayerColor.White, 1).WithBar(PlayerColor.Black, 1);

        Assert.Equal(25, GameStatistics.PipCount(board, PlayerColor.White, NardyVariant.Short));
        Assert.Equal(25, GameStatistics.PipCount(board, PlayerColor.Black, NardyVariant.Short));
    }

    [Fact]
    public void Короткие_нарды_считают_путь_по_номеру_пункта()
    {
        var board = Board.CreateEmpty()
            .WithPoint(Point.FromNumber(24), PlayerColor.White, 1)
            .WithPoint(Point.FromNumber(1), PlayerColor.Black, 1);

        Assert.Equal(24, GameStatistics.PipCount(board, PlayerColor.White, NardyVariant.Short));
        Assert.Equal(24, GameStatistics.PipCount(board, PlayerColor.Black, NardyVariant.Short));
    }

    [Fact]
    public void Длинные_нарды_считают_путь_Чёрных_по_собственным_номерам()
    {
        var board = Board.CreateEmpty()
            .WithPoint(Point.FromNumber(12), PlayerColor.Black, 1)
            .WithPoint(Point.FromNumber(24), PlayerColor.Black, 1);

        Assert.Equal(36, GameStatistics.PipCount(board, PlayerColor.Black, NardyVariant.Long));
    }

    [Fact]
    public void Домашняя_зона_длинных_нард_для_Чёрных_это_пункты_13_до_18()
    {
        var board = Board.CreateEmpty()
            .WithPoint(Point.FromNumber(13), PlayerColor.Black, 2)
            .WithPoint(Point.FromNumber(18), PlayerColor.Black, 1)
            .WithPoint(Point.FromNumber(19), PlayerColor.Black, 4);

        Assert.Equal(3, GameStatistics.HouseCount(board, PlayerColor.Black, NardyVariant.Long));
    }
}
