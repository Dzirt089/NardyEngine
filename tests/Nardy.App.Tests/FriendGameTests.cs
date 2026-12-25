using Nardy.App.Services;
using Nardy.App.Tests.Support;
using Nardy.App.ViewModels;

namespace Nardy.App.Tests;

/// <summary>Партия с другом (hot-seat): локальная игра Белых и Чёрных на одном устройстве без ИИ (спека 24).</summary>
public sealed class FriendGameTests
{
    private static MemorySettingsStore Settings(bool manualRoll, bool skipOpeningRoll)
    {
        var store = new MemorySettingsStore();
        store.Save(AppSettings.Default with { ManualRoll = manualRoll, SkipOpeningRoll = skipOpeningRoll, TutorialSeen = true });
        return store;
    }

    private static ViewModelFixture Fixture(ISettingsStore? settings = null, IGameHistoryStore? history = null)
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, settings: settings, history: history);
        fixture.ViewModel.OpenFriendGameCommand.Execute(null);
        fixture.ViewModel.PlayCommand.Execute(null);
        return fixture;
    }

    private static void PlayTurn(MainViewModel viewModel)
    {
        var mover = viewModel.Game.CurrentPlayer;
        while (!viewModel.IsGameOver && viewModel.Game.CurrentPlayer == mover)
        {
            var legal = viewModel.Game.GetLegalMoves();
            var result = viewModel.PlayMove(legal.Count == 0 ? Move.Pass() : legal[0]);
            Assert.True(result.IsSuccess, result.Error);
        }
    }

    private static Board LastCheckerPosition() =>
        Board.CreateEmpty()
            .WithHome(PlayerColor.White, 14)
            .WithPoint(Point.FromNumber(1), PlayerColor.White, 1)
            .WithPoint(Point.FromNumber(13), PlayerColor.Black, 15);

    private static Board BlockedEntryPosition()
    {
        var board = Board.CreateEmpty().WithBar(PlayerColor.White, 1).WithPoint(Point.FromNumber(1), PlayerColor.White, 14);
        for (var number = 19; number <= 24; number++)
        {
            board = board.WithPoint(Point.FromNumber(number), PlayerColor.Black, 2);
        }

        return board.WithPoint(Point.FromNumber(7), PlayerColor.Black, 3);
    }

    [Fact]
    public void Партия_с_другом_начинается_без_ИИ()
    {
        var viewModel = Fixture().ViewModel;

        Assert.True(viewModel.IsFriendGame && !viewModel.IsAiMode);
        Assert.False(viewModel.IsAiThinking);
        Assert.True(viewModel.CanRoll);
        Assert.Equal("Белые", viewModel.HumanPlateTitle);
        Assert.Equal("Чёрные", viewModel.OpponentPlateTitle);
        Assert.Equal(PlayerColor.White, viewModel.HumanPlayer);
        Assert.Equal("Ходят белые: бросьте кубики", viewModel.TurnHintText);
    }

    [Fact]
    public void Первый_ход_делают_Белые_и_подсказка_называет_цвет()
    {
        var viewModel = Fixture().ViewModel;
        viewModel.Roll();

        Assert.Equal(PlayerColor.White, viewModel.Game.CurrentPlayer);
        Assert.Equal("Ходят белые: выберите шашку", viewModel.TurnHintText);
    }

    [Fact]
    public void Ход_Белых_передаёт_очередь_Чёрным_по_закончить_ход()
    {
        var viewModel = Fixture().ViewModel;
        viewModel.Roll();
        PlayTurn(viewModel);

        Assert.True(viewModel.CanEndTurn);
        Assert.Equal("Ход сделан: «Закончить ход» или «Отмена хода»", viewModel.TurnHintText);
        Assert.True(viewModel.IsHumanTurnActive && !viewModel.IsOpponentTurnActive);

        viewModel.EndTurn();

        Assert.Equal(PlayerColor.Black, viewModel.Game.CurrentPlayer);
        Assert.True(viewModel.CanRoll);
        Assert.Equal("Ходят чёрные: бросьте кубики", viewModel.TurnHintText);
        Assert.True(viewModel.IsOpponentTurnActive && !viewModel.IsHumanTurnActive);

        viewModel.Roll();
        Assert.Equal("Ходят чёрные: выберите шашку", viewModel.TurnHintText);
        var before = viewModel.Game.Board;
        var moved = viewModel.PlayMove(viewModel.Game.GetLegalMoves()[0]);

        Assert.True(moved.IsSuccess && !viewModel.Game.Board.Equals(before));
    }

    [Fact]
    public void Пока_ход_не_подтверждён_ходить_нельзя()
    {
        var viewModel = Fixture().ViewModel;
        viewModel.Roll();
        PlayTurn(viewModel);

        var result = viewModel.PlayMove(Move.Play(Point.FromNumber(13), Point.FromNumber(12), 1));

        Assert.False(result.IsSuccess);
        Assert.Equal("Сейчас не ваш ход.", result.Error);
    }

    [Fact]
    public void Автобросок_сам_бросает_кубики_следующему_игроку()
    {
        var viewModel = Fixture(Settings(manualRoll: false, skipOpeningRoll: true)).ViewModel;
        Assert.NotNull(viewModel.Game.Dice);

        PlayTurn(viewModel);
        viewModel.EndTurn();

        Assert.Equal(PlayerColor.Black, viewModel.Game.CurrentPlayer);
        Assert.NotNull(viewModel.Game.Dice);
        Assert.Equal("Ходят чёрные: выберите шашку", viewModel.TurnHintText);
    }

    [Fact]
    public void Пропуск_хода_сразу_передаёт_очередь()
    {
        var viewModel = Fixture().ViewModel;
        viewModel.LoadPosition(BlockedEntryPosition(), PlayerColor.White, Dice.Of(1, 2));

        viewModel.Pass();

        Assert.Equal(PlayerColor.Black, viewModel.Game.CurrentPlayer);
        Assert.False(viewModel.CanEndTurn);
        Assert.Equal("Ходят чёрные: бросьте кубики", viewModel.TurnHintText);
    }

    [Fact]
    public void Отмена_хода_возвращает_кубики_того_же_игрока()
    {
        var viewModel = Fixture().ViewModel;
        var startBoard = viewModel.Game.Board;
        viewModel.Roll();
        var dice = viewModel.Game.Dice;
        viewModel.PlayMove(viewModel.Game.GetLegalMoves()[0]);

        viewModel.Undo();

        Assert.Equal(startBoard, viewModel.Game.Board);
        Assert.Equal(PlayerColor.White, viewModel.Game.CurrentPlayer);
        Assert.Equal(dice, viewModel.Game.Dice);
        Assert.False(viewModel.CanUndo);
    }

    [Fact]
    public void Розыгрыш_первого_хода_в_партии_с_другом_не_запускает_ИИ()
    {
        var viewModel = Fixture(Settings(manualRoll: false, skipOpeningRoll: false)).ViewModel;

        Assert.NotNull(viewModel.OpeningDice);
        Assert.NotNull(viewModel.Game.Dice);
        Assert.False(viewModel.IsAiThinking);
        var expectedColor = viewModel.OpeningDice!.Value.First > viewModel.OpeningDice.Value.Second ? PlayerColor.White : PlayerColor.Black;
        Assert.Equal(expectedColor, viewModel.Game.CurrentPlayer);
        Assert.Equal(
            expectedColor == PlayerColor.White ? "Ходят белые: выберите шашку" : "Ходят чёрные: выберите шашку",
            viewModel.TurnHintText);
    }

    [Fact]
    public void Партия_с_другом_не_даёт_подсказку()
    {
        var viewModel = Fixture().ViewModel;
        viewModel.Roll();

        Assert.False(viewModel.CanHint);
    }

    [Fact]
    public void Победа_в_партии_с_другом_называет_цвет()
    {
        var history = new MemoryGameHistoryStore();
        var viewModel = Fixture(history: history).ViewModel;
        viewModel.LoadPosition(LastCheckerPosition(), PlayerColor.White, Dice.Of(1, 2));

        var result = viewModel.PlayMove(viewModel.Game.GetLegalMoves()[0]);

        Assert.True(result.IsSuccess && viewModel.IsGameOver);
        Assert.Equal("Победа белых", viewModel.ResultTitle);
        Assert.Contains("Белые", viewModel.ResultDetails, StringComparison.Ordinal);
        Assert.Contains("Чёрные", viewModel.ResultDetails, StringComparison.Ordinal);
        var record = Assert.Single(history.Load());
        Assert.Equal(GameModes.Friend, record.Mode);
        Assert.True(record.Won);
        Assert.Equal(PlayerColor.White.Name, record.WinnerColor);
    }

    [Fact]
    public void Партия_с_другом_пишется_в_общую_историю_но_не_в_историю_уровня()
    {
        var history = new MemoryGameHistoryStore();
        var viewModel = Fixture(history: history).ViewModel;
        viewModel.LoadPosition(LastCheckerPosition(), PlayerColor.White, Dice.Of(1, 2));

        viewModel.PlayMove(viewModel.Game.GetLegalMoves()[0]);

        var record = Assert.Single(history.Load());
        Assert.Equal(string.Empty, record.Level);
        Assert.True(viewModel.HasRecentGames);
        Assert.Equal("Против этого соперника партий ещё не было", viewModel.LevelRecordText);
    }

    [Fact]
    public void Статистика_кубиков_называет_Белых_и_Чёрных()
    {
        var viewModel = Fixture().ViewModel;
        viewModel.Roll();
        PlayTurn(viewModel);
        viewModel.EndTurn();
        viewModel.Roll();

        Assert.Contains("Белые", viewModel.StatsDiceText, StringComparison.Ordinal);
        Assert.Contains("Чёрные", viewModel.StatsDiceText, StringComparison.Ordinal);
        Assert.Contains("Белые выбросили", viewModel.DiceLuckText, StringComparison.Ordinal);
        Assert.Contains("Партия с другом", viewModel.OpponentInfoText, StringComparison.Ordinal);
    }

    [Fact]
    public void Журнал_пишет_цвета_актёров()
    {
        var viewModel = Fixture().ViewModel;
        viewModel.Roll();
        PlayTurn(viewModel);
        viewModel.EndTurn();
        viewModel.Roll();
        PlayTurn(viewModel);
        viewModel.EndTurn();

        Assert.StartsWith("1. Белые: ", viewModel.MoveLog[0], StringComparison.Ordinal);
        Assert.StartsWith("2. Чёрные: ", viewModel.MoveLog[1], StringComparison.Ordinal);
    }
}
