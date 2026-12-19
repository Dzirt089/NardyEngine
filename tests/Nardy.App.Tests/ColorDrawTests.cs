using Nardy.App.Services;
using Nardy.App.Tests.Support;
using Nardy.App.ViewModels;

namespace Nardy.App.Tests;

/// <summary>Розыгрыш цвета в начале партии с ИИ: баннер, этапы, победитель и его первый ход.</summary>
public sealed class ColorDrawTests
{
    private static MemorySettingsStore Settings()
    {
        var store = new MemorySettingsStore();
        store.Save(AppSettings.Default with { ManualRoll = true, Level = DifficultyLevel.Novice.Name, TutorialSeen = true });
        return store;
    }

    private static ViewModelFixture Fixture(int seed = 1, PlayerColor? forced = null) =>
        new(seed, settings: Settings(), autoColorDraw: false, forceHumanColor: forced);

    [Fact]
    public void Новая_партия_с_ИИ_начинается_с_баннера_розыгрыша_цвета()
    {
        var viewModel = Fixture().ViewModel;

        Assert.True(viewModel.IsColorDrawOpen);
        Assert.Equal("Розыгрыш цвета", viewModel.ColorDrawTitle);
        Assert.Equal(ColorDrawStage.OpponentRoll, viewModel.ColorDrawStage);
        Assert.False(viewModel.CanRoll);
    }

    [Fact]
    public void Соперник_бросает_первым_и_его_кость_становится_видна()
    {
        var fixture = Fixture();
        var viewModel = fixture.ViewModel;
        var opponentDie = viewModel.ColorDrawOpponentDie;

        Assert.False(viewModel.ColorDrawOpponentVisible);
        viewModel.AdvanceColorDraw();

        Assert.Equal(ColorDrawStage.HumanRoll, viewModel.ColorDrawStage);
        Assert.True(viewModel.ColorDrawOpponentVisible);
        Assert.False(viewModel.ColorDrawHumanVisible);
        Assert.Equal(opponentDie.ToString(), viewModel.ColorDrawOpponentDieText);
        Assert.Contains(opponentDie.ToString(), viewModel.ColorDrawText, StringComparison.Ordinal);
    }

    [Fact]
    public void После_броска_человека_объявляется_победитель_розыгрыша()
    {
        var fixture = Fixture();
        var viewModel = fixture.ViewModel;
        viewModel.AdvanceColorDraw();
        viewModel.AdvanceColorDraw();

        Assert.Equal(ColorDrawStage.Result, viewModel.ColorDrawStage);
        Assert.True(viewModel.ColorDrawOpponentVisible);
        Assert.True(viewModel.ColorDrawHumanVisible);
        Assert.Equal(viewModel.ColorDrawHumanDie.ToString(), viewModel.ColorDrawHumanDieText);
        Assert.Contains("первыми ходите вы — белые.", viewModel.ColorDrawText, StringComparison.Ordinal);
        Assert.True(viewModel.IsColorDrawOpen);
    }

    [Fact]
    public void Победитель_розыгрыша_начинает_партию_со_своими_кубиками()
    {
        var fixture = Fixture();
        var viewModel = fixture.ViewModel;
        fixture.DrainColorDraw();

        Assert.False(viewModel.IsColorDrawOpen);
        Assert.Equal(ColorDrawStage.Hidden, viewModel.ColorDrawStage);
        Assert.Equal(PlayerColor.White, viewModel.HumanPlayer);
        Assert.Equal(PlayerColor.White, viewModel.Game.CurrentPlayer);
        Assert.Equal(viewModel.OpeningDice, viewModel.Game.Dice);
        Assert.StartsWith("Розыгрыш цвета", viewModel.StatusText, StringComparison.Ordinal);
        Assert.False(viewModel.CanRoll);
    }

    [Fact]
    public void Если_выиграл_соперник_человек_играет_чёрными_а_ИИ_начинает_думать()
    {
        var fixture = Fixture(forced: PlayerColor.Black);
        var viewModel = fixture.ViewModel;
        viewModel.AdvanceColorDraw();
        viewModel.AdvanceColorDraw();

        Assert.Contains("первыми ходит соперник — белые, вы играете чёрными.", viewModel.ColorDrawText, StringComparison.Ordinal);

        viewModel.AdvanceColorDraw();

        Assert.False(viewModel.IsColorDrawOpen);
        Assert.Equal(PlayerColor.Black, viewModel.HumanPlayer);
        Assert.Equal(PlayerColor.White, viewModel.Game.CurrentPlayer);
        Assert.Equal("Вы · Чёрные", viewModel.HumanPlateTitle);
        Assert.Equal("Соперник · Белые", viewModel.OpponentPlateTitle);
        Assert.True(viewModel.IsAiThinking);
    }

    [Fact]
    public void Розыгрыш_цвета_не_даёт_равенства_ни_на_одном_seed()
    {
        var ties = Enumerable.Range(0, 60).Count(seed =>
        {
            var viewModel = Fixture(seed).ViewModel;
            return viewModel.ColorDrawHumanDie == viewModel.ColorDrawOpponentDie;
        });

        Assert.Equal(0, ties);
    }

    [Fact]
    public void Розыгрыш_цвета_работает_и_для_длинных_нард()
    {
        var fixture = Fixture();
        var viewModel = fixture.ViewModel;
        viewModel.SelectedVariant = viewModel.Variants.First(option => option.Variant == NardyVariant.Long);
        viewModel.NewGame();

        Assert.True(viewModel.IsColorDrawOpen);

        fixture.DrainColorDraw();

        Assert.False(viewModel.IsColorDrawOpen);
        Assert.Equal(NardyVariant.Long, viewModel.SelectedVariant.Variant);
        Assert.Equal(viewModel.OpeningDice, viewModel.Game.Dice);
    }

    [Fact]
    public void В_партии_с_другом_баннер_розыгрыша_цвета_не_показывается()
    {
        var fixture = Fixture();
        fixture.ViewModel.OpenFriendGameCommand.Execute(null);
        fixture.ViewModel.PlayCommand.Execute(null);

        Assert.False(fixture.ViewModel.IsColorDrawOpen);
    }
}
