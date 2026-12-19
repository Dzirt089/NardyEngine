using Nardy.App.Services;
using Nardy.App.Tests.Support;

namespace Nardy.App.Tests;

/// <summary>Итоги партии и прогресс: график пипсов, удача кубиков, запись в историю (спека 19).</summary>
public sealed class ProgressTests
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(60);
    private static readonly DateTimeOffset Moment = new(2026, 12, 19, 6, 45, 0, TimeSpan.Zero);

    private static ViewModelFixture Fixture(IGameHistoryStore? history = null)
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, history: history, time: new FixedTimeProvider(Moment));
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

    private static ViewModelFixture FinishedFixture(IGameHistoryStore history)
    {
        var fixture = Fixture(history);
        fixture.ViewModel.LoadPosition(LastCheckerPosition(), PlayerColor.White);
        fixture.ViewModel.Roll();
        fixture.ViewModel.PlayMove(fixture.ViewModel.Game.GetLegalMoves()[0]);
        return fixture;
    }

    [Fact]
    public void В_начале_партии_график_пипсов_содержит_одну_точку()
    {
        Assert.Single(Fixture().ViewModel.PipHistory);
    }

    [Fact]
    public void Стартовая_точка_графика_равна_пипсам_человека()
    {
        var viewModel = Fixture().ViewModel;

        Assert.Equal(GameStatistics.PipCount(viewModel.Game.Board, PlayerColor.White, NardyVariant.Short), viewModel.PipHistory[0].Human);
    }

    [Fact]
    public async Task После_хода_человека_и_ответа_соперника_в_графике_три_точки()
    {
        var fixture = Fixture();
        fixture.PlayHumanTurn();
        for (var attempt = 0; attempt < 600 && fixture.ViewModel.Game.CurrentPlayer != PlayerColor.White; attempt++)
        {
            await fixture.Dispatcher.WaitForPostAsync(Wait);
            fixture.Dispatcher.RunAll();
        }

        Assert.Equal(3, fixture.ViewModel.PipHistory.Count);
    }

    [Fact]
    public void Удача_кубиков_показывает_очки_человека()
    {
        var fixture = Fixture();
        fixture.ViewModel.Roll();
        var pips = fixture.ViewModel.Game.Dice!.Value.Values().Sum();

        Assert.Contains($"вы выбросили {pips}", fixture.ViewModel.DiceLuckText, StringComparison.Ordinal);
    }

    [Fact]
    public void Законченная_партия_записывается_в_историю()
    {
        var history = new MemoryGameHistoryStore();
        FinishedFixture(history);

        Assert.Single(history.Load());
    }

    [Fact]
    public void Партия_записывается_в_историю_один_раз()
    {
        var history = new MemoryGameHistoryStore();
        var fixture = FinishedFixture(history);
        fixture.ViewModel.EndTurn();

        Assert.Single(history.Load());
    }

    [Fact]
    public void Время_записи_берётся_из_часов_приложения()
    {
        var history = new MemoryGameHistoryStore();
        FinishedFixture(history);

        Assert.Equal(Moment, history.Load()[0].FinishedAt);
    }

    [Fact]
    public void Победа_отмечается_в_записи()
    {
        var history = new MemoryGameHistoryStore();
        FinishedFixture(history);

        Assert.True(history.Load()[0].Won);
    }

    [Fact]
    public void После_победы_лобби_показывает_одну_победу_над_уровнем()
    {
        var history = new MemoryGameHistoryStore();
        var fixture = FinishedFixture(history);

        Assert.Equal("Против этого соперника: побед 1 из 1", fixture.ViewModel.LevelRecordText);
    }

    [Fact]
    public void Без_партий_лобби_сообщает_что_игр_не_было()
    {
        Assert.Equal("Против этого соперника партий ещё не было", Fixture().ViewModel.LevelRecordText);
    }

    [Fact]
    public void Сыгранная_партия_попадает_в_список_последних()
    {
        var history = new MemoryGameHistoryStore();
        var fixture = FinishedFixture(history);

        Assert.Single(fixture.ViewModel.RecentGames);
    }

    [Fact]
    public void Строка_последней_партии_показывает_местное_время()
    {
        var history = new MemoryGameHistoryStore();
        history.Append(new GameRecord(Moment, "Short", "Короткие", "Novice", "Новичок", true, 20, 0, 0, 80, 70));
        var fixture = new ViewModelFixture(
            ViewModelFixture.SeedWithoutDouble,
            history: history,
            time: new FixedTimeProvider(Moment, TimeZoneInfo.CreateCustomTimeZone("MSK", TimeSpan.FromHours(3), "MSK", "MSK")));

        Assert.StartsWith("19.12 09:45", fixture.ViewModel.RecentGames[0], StringComparison.Ordinal);
    }
}
