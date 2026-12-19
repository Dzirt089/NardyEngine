using Nardy.App.Services;
using Nardy.App.Tests.Support;

namespace Nardy.App.Tests;

/// <summary>Номер и сторона броска в снимке доски, настройка «Уменьшить анимации» (спека 15, §4.3, §7).</summary>
public sealed class DiceRollSnapshotTests
{
    private static readonly TimeSpan AiTimeout = TimeSpan.FromSeconds(10);

    private static ViewModelFixture Fixture(ISettingsStore? settings = null) =>
        new(ViewModelFixture.SeedWithoutDouble, settings: settings);

    [Fact]
    public void Бросок_человека_увеличивает_номер_броска()
    {
        var fixture = Fixture();
        fixture.ViewModel.LoadPosition(fixture.ViewModel.Game.Board, PlayerColor.White);
        var before = fixture.ViewModel.Board.RollId;

        fixture.ViewModel.Roll();

        Assert.Equal(before + 1, fixture.ViewModel.Board.RollId);
    }

    [Fact]
    public void Бросок_человека_помечен_как_бросок_человека()
    {
        var fixture = Fixture();

        fixture.ViewModel.Roll();

        Assert.True(fixture.ViewModel.Board.RollByHuman);
    }

    [Fact]
    public async Task Бросок_ИИ_помечен_как_бросок_соперника()
    {
        var fixture = Fixture();
        fixture.PlayHumanTurn();

        var rolledByAi = fixture.ViewModel.Board.RollByHuman;
        await fixture.Dispatcher.WaitForPostAsync(AiTimeout);
        fixture.Dispatcher.RunAll();

        Assert.False(rolledByAi);
    }

    [Fact]
    public void Отмена_хода_не_меняет_номер_броска()
    {
        var fixture = Fixture();
        fixture.ViewModel.Roll();
        var rolled = fixture.ViewModel.Board.RollId;
        fixture.ViewModel.PlayMove(fixture.ViewModel.Game.GetLegalMoves()[0]);

        fixture.ViewModel.Undo();

        Assert.Equal(rolled, fixture.ViewModel.Board.RollId);
    }

    [Fact]
    public void Новая_партия_меняет_номер_броска()
    {
        var fixture = Fixture();
        fixture.ViewModel.Roll();
        var rolled = fixture.ViewModel.Board.RollId;

        fixture.ViewModel.NewGame();

        Assert.NotEqual(rolled, fixture.ViewModel.Board.RollId);
    }

    [Fact]
    public void По_умолчанию_анимации_не_уменьшены()
    {
        Assert.False(Fixture().ViewModel.ReduceMotion);
    }

    [Fact]
    public void Уменьшение_анимаций_сохраняется_в_настройки()
    {
        var fixture = Fixture();

        fixture.ViewModel.ReduceMotion = true;

        Assert.True(fixture.Settings.Load().Value.ReduceMotion);
    }

    [Fact]
    public void Сохранённое_уменьшение_анимаций_применяется_при_создании()
    {
        var settings = new MemorySettingsStore();
        settings.Save(AppSettings.Default with { ReduceMotion = true });

        Assert.True(Fixture(settings).ViewModel.ReduceMotion);
    }
}
