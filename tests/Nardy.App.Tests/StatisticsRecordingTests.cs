using Nardy.App.Services;
using Nardy.App.Tests.Support;

namespace Nardy.App.Tests;

/// <summary>Запись подробной статистики для всех режимов (спека 37).</summary>
public sealed class StatisticsRecordingTests
{
    private static ViewModelFixture Fixture(MemoryGameHistoryStore history)
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, history: history, forceHumanColor: PlayerColor.White);
        fixture.ViewModel.SelectedLevel = fixture.ViewModel.Levels[0];
        fixture.ViewModel.NewGame();
        return fixture;
    }

    /// <summary>Белым остаётся снять одну шашку с пункта 1: любой бросок заканчивает партию.</summary>
    private static Board LastCheckerPosition() =>
        Board.CreateEmpty()
            .WithHome(PlayerColor.White, 14)
            .WithPoint(Point.FromNumber(1), PlayerColor.White, 1)
            .WithPoint(Point.FromNumber(13), PlayerColor.Black, 15);

    [Fact]
    public void Партия_с_ИИ_пишет_режим_сложность_цвет_и_победителя()
    {
        var history = new MemoryGameHistoryStore();
        var fixture = Fixture(history);
        fixture.ViewModel.LoadPosition(LastCheckerPosition(), PlayerColor.White);
        fixture.ViewModel.Roll();
        fixture.ViewModel.PlayMove(fixture.ViewModel.Game.GetLegalMoves()[0]);

        var record = Assert.Single(history.Load());
        Assert.Equal(GameModes.Ai, record.Mode);
        Assert.Equal(fixture.ViewModel.SelectedLevel.Level.Name, record.Level);
        Assert.Equal(PlayerColor.White.Name, record.HumanColor);
        Assert.Equal(PlayerColor.White.Name, record.WinnerColor);
        Assert.True(record.Won);
    }

    [Fact]
    public void Сводка_статистики_обновляется_после_партии()
    {
        var history = new MemoryGameHistoryStore();
        var fixture = Fixture(history);
        fixture.ViewModel.LoadPosition(LastCheckerPosition(), PlayerColor.White);
        fixture.ViewModel.Roll();
        fixture.ViewModel.PlayMove(fixture.ViewModel.Game.GetLegalMoves()[0]);

        Assert.True(fixture.ViewModel.HasStats);
        Assert.Equal("1", fixture.ViewModel.StatsGamesText);
        Assert.Equal("1", fixture.ViewModel.StatsWinsText);
        Assert.Equal("0", fixture.ViewModel.StatsLossesText);
        Assert.Single(fixture.ViewModel.StatsModeItems);
        Assert.Single(fixture.ViewModel.StatsLevelItems);
    }

    [Fact]
    public void Запись_статистики_переживает_перезагрузку_из_памяти()
    {
        var history = new MemoryGameHistoryStore();
        var first = Fixture(history);
        first.ViewModel.LoadPosition(LastCheckerPosition(), PlayerColor.White);
        first.ViewModel.Roll();
        first.ViewModel.PlayMove(first.ViewModel.Game.GetLegalMoves()[0]);

        var second = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, history: history);

        Assert.True(second.ViewModel.HasStats);
        Assert.Equal("1", second.ViewModel.StatsWinsText);
    }
}
