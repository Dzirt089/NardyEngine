using Nardy.App.Controls;
using Nardy.App.Services;
using Nardy.App.Tests.Support;
using Nardy.App.ViewModels;

namespace Nardy.App.Tests;

/// <summary>Лобби и экран-арена в модели представления: переходы, плашки игроков, кнопка по ситуации, бросок тапом (спека 16, §3–4).</summary>
public sealed class ArenaViewModelTests
{
    private static ViewModelFixture Fixture() => new(ViewModelFixture.SeedWithoutDouble, settings: NoviceSettings());

    private static MemorySettingsStore NoviceSettings()
    {
        var store = new MemorySettingsStore();
        store.Save(AppSettings.Default with { ManualRoll = true, Level = DifficultyLevel.Novice.Name, TutorialSeen = true });
        return store;
    }

    private static MainViewModel Model() => Fixture().ViewModel;

    private static MainViewModel BlackHuman() =>
        new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, settings: NoviceSettings(), forceHumanColor: PlayerColor.Black).ViewModel;

    private static MainViewModel WithoutDice()
    {
        var viewModel = Model();
        viewModel.LoadPosition(viewModel.Game.Board, PlayerColor.White);
        return viewModel;
    }

    [Fact]
    public void По_умолчанию_лобби_закрыто()
    {
        Assert.False(Model().IsLobbyOpen);
    }

    [Fact]
    public void Открытие_лобби_показывает_лобби()
    {
        var viewModel = Model();

        viewModel.OpenLobby();

        Assert.True(viewModel.IsLobbyOpen);
    }

    [Fact]
    public void Команда_играть_закрывает_лобби()
    {
        var viewModel = Model();
        viewModel.OpenLobby();

        viewModel.PlayCommand.Execute(null);

        Assert.False(viewModel.IsLobbyOpen);
    }

    [Fact]
    public void Команда_играть_начинает_партию_после_розыгрыша_цвета()
    {
        var viewModel = BlackHuman();
        viewModel.OpenLobby();

        viewModel.PlayCommand.Execute(null);

        Assert.Equal(PlayerColor.Black, viewModel.HumanPlayer);
    }

    [Fact]
    public void Пока_открыто_лобби_ИИ_не_начинает_ход()
    {
        var fixture = new ViewModelFixture(
            ViewModelFixture.SeedWithoutDouble,
            settings: NoviceSettings(),
            autoColorDraw: false,
            forceHumanColor: PlayerColor.Black);
        fixture.ViewModel.OpenLobby();

        fixture.ViewModel.NewGame();

        Assert.False(fixture.ViewModel.IsAiThinking);
        Assert.True(fixture.ViewModel.IsColorDrawOpen);
    }

    [Fact]
    public void Команда_играть_запускает_первый_ход_ИИ_за_Чёрных()
    {
        var viewModel = BlackHuman();
        viewModel.OpenLobby();

        viewModel.PlayCommand.Execute(null);

        Assert.True(viewModel.IsAiThinking);
    }

    [Fact]
    public void При_запуске_продолжить_партию_нельзя()
    {
        var viewModel = Model();

        viewModel.OpenLobby();

        Assert.False(viewModel.CanContinue);
    }

    [Fact]
    public void Из_идущей_партии_в_лобби_можно_продолжить()
    {
        var viewModel = Model();
        viewModel.OpenLobby();
        viewModel.PlayCommand.Execute(null);

        viewModel.OpenLobbyCommand.Execute(null);

        Assert.True(viewModel.CanContinue);
    }

    [Fact]
    public void Продолжение_возвращает_ту_же_партию()
    {
        var viewModel = Model();
        viewModel.OpenLobby();
        viewModel.PlayCommand.Execute(null);
        viewModel.Roll();
        var dice = viewModel.Game.Dice;
        viewModel.OpenLobbyCommand.Execute(null);

        viewModel.ContinueCommand.Execute(null);

        Assert.Equal(dice, viewModel.Game.Dice);
    }

    [Fact]
    public void Продолжение_закрывает_лобби()
    {
        var viewModel = Model();
        viewModel.OpenLobby();
        viewModel.PlayCommand.Execute(null);
        viewModel.OpenLobbyCommand.Execute(null);

        viewModel.ContinueCommand.Execute(null);

        Assert.False(viewModel.IsLobbyOpen);
    }

    [Fact]
    public void Плашка_человека_называет_его_цвет()
    {
        Assert.Equal("Вы · Белые", Model().HumanPlateTitle);
    }

    [Fact]
    public void Плашка_соперника_называет_его_цвет()
    {
        Assert.Equal("Соперник · Чёрные", Model().OpponentPlateTitle);
    }

    [Fact]
    public void Плашки_показывают_пипсы_стартовой_позиции()
    {
        var viewModel = Model();
        var expected = GameStatisticsText(viewModel, PlayerColor.White);

        Assert.Equal(expected, viewModel.HumanPipText);
    }

    [Fact]
    public void Плашка_соперника_показывает_его_пипсы()
    {
        var viewModel = Model();
        var expected = GameStatisticsText(viewModel, PlayerColor.Black);

        Assert.Equal(expected, viewModel.OpponentPipText);
    }

    [Fact]
    public void По_умолчанию_человек_на_плашке_играет_Белыми()
    {
        Assert.True(Model().IsHumanWhite);
    }

    [Fact]
    public void За_Чёрных_плашка_человека_не_белая()
    {
        var viewModel = BlackHuman();
        viewModel.OpenLobby();

        viewModel.PlayCommand.Execute(null);

        Assert.False(viewModel.IsHumanWhite);
    }

    [Fact]
    public void В_начале_партии_подсвечена_плашка_человека()
    {
        Assert.True(Model().IsHumanTurnActive);
    }

    [Fact]
    public void Во_время_хода_ИИ_подсвечена_плашка_соперника()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.SelectedLevel = fixture.ViewModel.Levels[0];
        fixture.ViewModel.NewGame();

        fixture.PlayHumanTurn();

        Assert.True(fixture.ViewModel.IsOpponentTurnActive);
    }

    [Fact]
    public void Главная_кнопка_до_броска_бросает_кубики()
    {
        Assert.Equal("Бросить кубики", WithoutDice().PrimaryActionText);
    }

    [Fact]
    public void Главная_кнопка_до_броска_доступна()
    {
        Assert.True(WithoutDice().HasPrimaryAction);
    }

    [Fact]
    public void Главная_кнопка_бросает_кубики()
    {
        var viewModel = WithoutDice();

        viewModel.PrimaryActionCommand.Execute(null);

        Assert.NotNull(viewModel.Game.Dice);
    }

    [Fact]
    public void После_броска_главной_кнопки_нет()
    {
        var viewModel = WithoutDice();

        viewModel.PrimaryActionCommand.Execute(null);

        Assert.False(viewModel.HasPrimaryAction);
    }

    [Fact]
    public void Тап_по_доске_до_броска_бросает_кубики()
    {
        var viewModel = WithoutDice();

        viewModel.OnBoardClick(BoardHit.OfPoint(1));

        Assert.NotNull(viewModel.Game.Dice);
    }

    [Fact]
    public void Тап_по_доске_во_время_хода_ИИ_не_бросает_кубики()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.SelectedLevel = fixture.ViewModel.Levels[0];
        fixture.ViewModel.NewGame();
        fixture.PlayHumanTurn();
        var dice = fixture.ViewModel.Game.Dice;

        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(1));

        Assert.Equal(dice, fixture.ViewModel.Game.Dice);
    }

    private static string GameStatisticsText(MainViewModel viewModel, PlayerColor color) =>
        $"Пипсы: {Nardy.App.Services.GameStatistics.PipCount(viewModel.Game.Board, color, viewModel.SelectedVariant.Variant)}";
}
