using Nardy.App.Controls;
using Nardy.App.Services;
using Nardy.App.Tests.Support;
using Nardy.App.ViewModels;

namespace Nardy.App.Tests;

/// <summary>Автобросок, «Закончить ход», «Отмена хода» после всех шагов, подсказка хода и ход на сумму кубиков (спека 17, §3.2–3.3).</summary>
public sealed class TurnFlowTests
{
    private static readonly TimeSpan AiWait = TimeSpan.FromSeconds(60);

    private static ViewModelFixture AutoFixture()
    {
        var store = new MemorySettingsStore();
        store.Save(AppSettings.Default);
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, settings: store);
        fixture.ViewModel.SelectedLevel = fixture.ViewModel.Levels[0];
        fixture.ViewModel.NewGame();
        return fixture;
    }

    private static ViewModelFixture ManualFixture()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.SelectedLevel = fixture.ViewModel.Levels[0];
        fixture.ViewModel.NewGame();
        return fixture;
    }

    private static void PlayAllSteps(MainViewModel viewModel)
    {
        while (viewModel.Game.CurrentPlayer == viewModel.HumanPlayer && viewModel.Game.GetLegalMoves() is { Count: > 0 } legal)
        {
            viewModel.PlayMove(legal[0]);
        }
    }

    [Fact]
    public void По_умолчанию_кубики_бросаются_автоматически()
    {
        Assert.False(AppSettings.Default.ManualRoll);
    }

    [Fact]
    public void Новая_партия_за_Белых_сразу_бросает_кубики()
    {
        var fixture = AutoFixture();

        Assert.NotNull(fixture.ViewModel.Game.Dice);
    }

    [Fact]
    public void В_ручном_режиме_первый_ход_идёт_кубиками_розыгрыша_цвета()
    {
        var fixture = ManualFixture();

        Assert.NotNull(fixture.ViewModel.Game.Dice);
        Assert.Equal(fixture.ViewModel.OpeningDice, fixture.ViewModel.Game.Dice);
    }

    [Fact]
    public void После_всех_шагов_ход_ждёт_подтверждения()
    {
        var fixture = AutoFixture();

        PlayAllSteps(fixture.ViewModel);

        Assert.True(fixture.ViewModel.CanEndTurn);
    }

    [Fact]
    public void До_подтверждения_соперник_не_думает()
    {
        var fixture = AutoFixture();

        PlayAllSteps(fixture.ViewModel);

        Assert.False(fixture.ViewModel.IsAiThinking);
    }

    [Fact]
    public void Закончить_ход_передаёт_очередь_сопернику()
    {
        var fixture = AutoFixture();
        PlayAllSteps(fixture.ViewModel);

        fixture.ViewModel.EndTurn();

        Assert.True(fixture.ViewModel.IsAiThinking);
    }

    [Fact]
    public void После_всех_шагов_главная_кнопка_закончить_ход()
    {
        var fixture = AutoFixture();

        PlayAllSteps(fixture.ViewModel);

        Assert.Equal("Закончить ход", fixture.ViewModel.PrimaryActionText);
    }

    [Fact]
    public void После_всех_шагов_ход_можно_отменить()
    {
        var fixture = AutoFixture();

        PlayAllSteps(fixture.ViewModel);

        Assert.True(fixture.ViewModel.CanUndo);
    }

    [Fact]
    public void Отмена_после_всех_шагов_возвращает_кубики_по_одному()
    {
        var fixture = AutoFixture();
        PlayAllSteps(fixture.ViewModel);

        fixture.ViewModel.Undo();
        var afterFirst = fixture.ViewModel.Game.RemainingDice.Count;
        fixture.ViewModel.Undo();

        Assert.Equal(1, afterFirst);
        Assert.Equal(2, fixture.ViewModel.Game.RemainingDice.Count);
    }

    [Fact]
    public void Отмена_после_всех_шагов_снимает_ожидание_подтверждения()
    {
        var fixture = AutoFixture();
        PlayAllSteps(fixture.ViewModel);

        fixture.ViewModel.Undo();

        Assert.False(fixture.ViewModel.CanEndTurn);
    }

    [Fact]
    public void Пропуск_хода_передаёт_очередь_сразу()
    {
        var fixture = AutoFixture();
        var board = Board.CreateEmpty()
            .WithPoint(Point.FromNumber(24), PlayerColor.White, 1)
            .WithPoint(Point.FromNumber(23), PlayerColor.Black, 2)
            .WithPoint(Point.FromNumber(22), PlayerColor.Black, 2);
        fixture.ViewModel.LoadPosition(board, PlayerColor.White, Dice.Of(1, 2));

        fixture.ViewModel.Pass();

        Assert.True(fixture.ViewModel.IsAiThinking);
    }

    [Fact]
    public void Победный_шаг_не_ждёт_подтверждения()
    {
        var fixture = AutoFixture();
        var board = Board.CreateEmpty()
            .WithPoint(Point.FromNumber(1), PlayerColor.White, 1)
            .WithHome(PlayerColor.White, 14)
            .WithPoint(Point.FromNumber(20), PlayerColor.Black, 2);
        fixture.ViewModel.LoadPosition(board, PlayerColor.White, Dice.Of(1, 2));

        PlayAllSteps(fixture.ViewModel);

        Assert.False(fixture.ViewModel.CanEndTurn);
    }

    [Fact]
    public async Task После_хода_соперника_кубики_человека_бросаются_сами()
    {
        var fixture = AutoFixture();
        PlayAllSteps(fixture.ViewModel);
        fixture.ViewModel.EndTurn();
        await fixture.Dispatcher.WaitForPostAsync(AiWait);

        fixture.Dispatcher.RunAll();

        Assert.NotNull(fixture.ViewModel.Game.Dice);
    }

    [Fact]
    public void В_начале_хода_подсказка_предлагает_выбрать_шашку()
    {
        var fixture = AutoFixture();

        Assert.Equal("Ваш ход: выберите шашку", fixture.ViewModel.TurnHintText);
    }

    [Fact]
    public void После_выбора_шашки_подсказка_предлагает_цель()
    {
        var fixture = AutoFixture();
        var from = fixture.ViewModel.Game.GetLegalMoves().First(move => !move.IsBarEntry).From;

        fixture.ViewModel.OnBoardClick(new BoardHit(BoardHitKind.Point, from.Number));

        Assert.Equal("Выберите, куда пойти", fixture.ViewModel.TurnHintText);
    }

    [Fact]
    public void После_всех_шагов_подсказка_предлагает_закончить_или_отменить()
    {
        var fixture = AutoFixture();

        PlayAllSteps(fixture.ViewModel);

        Assert.Equal("Ход сделан: «Закончить ход» или «Отмена хода»", fixture.ViewModel.TurnHintText);
    }

    [Fact]
    public void На_ходе_человека_подсказка_акцентная()
    {
        var fixture = AutoFixture();

        Assert.True(fixture.ViewModel.IsTurnHintAccent);
    }

    [Fact]
    public void Шашки_с_ходами_отмечены_в_снимке()
    {
        var fixture = AutoFixture();
        var from = fixture.ViewModel.Game.GetLegalMoves().First(move => !move.IsBarEntry).From;

        Assert.Contains(from.Number, fixture.ViewModel.Board.MovablePoints);
    }

    [Fact]
    public void Пока_соперник_думает_шашки_не_отмечены()
    {
        var fixture = AutoFixture();
        PlayAllSteps(fixture.ViewModel);

        fixture.ViewModel.EndTurn();

        Assert.Empty(fixture.ViewModel.Board.MovablePoints);
    }

    [Fact]
    public void Цели_выбранной_шашки_включают_сумму_кубиков()
    {
        var fixture = AutoFixture();
        var board = Board.CreateEmpty()
            .WithPoint(Point.FromNumber(20), PlayerColor.White, 1)
            .WithPoint(Point.FromNumber(1), PlayerColor.Black, 2);
        fixture.ViewModel.LoadPosition(board, PlayerColor.White, Dice.Of(3, 5));

        fixture.ViewModel.OnBoardClick(new BoardHit(BoardHitKind.Point, 20));

        Assert.Contains(12, fixture.ViewModel.Board.TargetPoints);
    }

    [Fact]
    public void Тап_по_сумме_кубиков_проигрывает_оба_шага()
    {
        var fixture = AutoFixture();
        var board = Board.CreateEmpty()
            .WithPoint(Point.FromNumber(20), PlayerColor.White, 1)
            .WithPoint(Point.FromNumber(1), PlayerColor.Black, 2);
        fixture.ViewModel.LoadPosition(board, PlayerColor.White, Dice.Of(3, 5));
        fixture.ViewModel.OnBoardClick(new BoardHit(BoardHitKind.Point, 20));

        fixture.ViewModel.OnBoardClick(new BoardHit(BoardHitKind.Point, 12));

        Assert.Equal(1, fixture.ViewModel.Game.Board.GetCheckers(Point.FromNumber(12), PlayerColor.White));
    }

    [Fact]
    public void Ручной_бросок_сохраняется_в_настройках()
    {
        var fixture = AutoFixture();

        fixture.ViewModel.AutoRoll = false;

        Assert.True(fixture.Settings.Load().Value.ManualRoll);
    }

    [Fact]
    public void Статистика_кубиков_учитывает_бросок_человека()
    {
        var fixture = AutoFixture();

        Assert.Contains("вы: бросков 1", fixture.ViewModel.StatsDiceText);
    }

    [Fact]
    public void Победа_показывает_карточку_победы()
    {
        var fixture = AutoFixture();
        var board = Board.CreateEmpty()
            .WithPoint(Point.FromNumber(1), PlayerColor.White, 1)
            .WithHome(PlayerColor.White, 14)
            .WithPoint(Point.FromNumber(20), PlayerColor.Black, 2);
        fixture.ViewModel.LoadPosition(board, PlayerColor.White, Dice.Of(1, 2));

        PlayAllSteps(fixture.ViewModel);

        Assert.Equal("Победа", fixture.ViewModel.ResultTitle);
    }

    [Fact]
    public void Пока_партия_идёт_карточки_итога_нет()
    {
        var fixture = AutoFixture();

        Assert.Empty(fixture.ViewModel.ResultTitle);
    }
}
