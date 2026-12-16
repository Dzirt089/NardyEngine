using Nardy.App.Services;
using Nardy.App.Tests.Support;

namespace Nardy.App.Tests;

public sealed class MainViewModelColorTests
{
    private static readonly TimeSpan AiWait = TimeSpan.FromSeconds(60);

    private static ViewModelFixture BlackHumanFixture()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.SelectedLevel = fixture.ViewModel.Levels[0];
        fixture.ViewModel.HumanColor = fixture.ViewModel.Colors.First(option => option.Color == PlayerColor.Black);
        fixture.ViewModel.NewGame();
        return fixture;
    }

    [Fact]
    public void Цвет_человека_по_умолчанию_Белые()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);

        Assert.Equal(PlayerColor.White, fixture.ViewModel.HumanPlayer);
    }

    [Fact]
    public void Выбор_цвета_не_меняет_идущую_партию()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);

        fixture.ViewModel.HumanColor = fixture.ViewModel.Colors.First(option => option.Color == PlayerColor.Black);

        Assert.Equal(PlayerColor.White, fixture.ViewModel.HumanPlayer);
    }

    [Fact]
    public void Новая_партия_применяет_выбранный_цвет()
    {
        var fixture = BlackHumanFixture();

        Assert.Equal(PlayerColor.Black, fixture.ViewModel.HumanPlayer);
    }

    [Fact]
    public void Если_человек_играет_Чёрными_первый_ход_делает_ИИ()
    {
        var fixture = BlackHumanFixture();

        Assert.True(fixture.ViewModel.IsAiThinking && fixture.ViewModel.Game.CurrentPlayer == PlayerColor.White);
    }

    [Fact]
    public void Пока_ИИ_ходит_первым_человек_Чёрными_бросить_не_может()
    {
        var fixture = BlackHumanFixture();

        Assert.False(fixture.ViewModel.CanRoll);
    }

    [Fact]
    public async Task После_первого_хода_ИИ_очередь_у_человека_Чёрными()
    {
        var fixture = BlackHumanFixture();
        await fixture.Dispatcher.WaitForPostAsync(AiWait);

        fixture.Dispatcher.RunAll();

        Assert.Equal(PlayerColor.Black, fixture.ViewModel.Game.CurrentPlayer);
    }

    [Fact]
    public async Task После_первого_хода_ИИ_человек_Чёрными_может_бросить()
    {
        var fixture = BlackHumanFixture();
        await fixture.Dispatcher.WaitForPostAsync(AiWait);

        fixture.Dispatcher.RunAll();

        Assert.True(fixture.ViewModel.CanRoll);
    }

    [Fact]
    public async Task Человек_Чёрными_применяет_ход_после_хода_ИИ()
    {
        var fixture = BlackHumanFixture();
        await fixture.Dispatcher.WaitForPostAsync(AiWait);
        fixture.Dispatcher.RunAll();
        fixture.ViewModel.Roll();
        var before = fixture.ViewModel.Game.Board;

        var result = fixture.ViewModel.PlayMove(fixture.ViewModel.Game.GetLegalMoves()[0]);

        Assert.True(result.IsSuccess && !fixture.ViewModel.Game.Board.Equals(before));
    }

    [Fact]
    public async Task Ход_ИИ_подсвечивается_как_последний()
    {
        var fixture = BlackHumanFixture();
        await fixture.Dispatcher.WaitForPostAsync(AiWait);

        fixture.Dispatcher.RunAll();

        Assert.NotEmpty(fixture.ViewModel.Board.LastMovePoints);
    }

    [Fact]
    public void Ход_человека_подсвечивается_как_последний()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.Roll();
        var move = fixture.ViewModel.Game.GetLegalMoves()[0];

        fixture.ViewModel.PlayMove(move);

        Assert.Contains(move.To.Number, fixture.ViewModel.Board.LastMovePoints);
    }

    [Fact]
    public void Отмена_хода_убирает_подсветку_отменённого_хода()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.Roll();
        fixture.ViewModel.PlayMove(fixture.ViewModel.Game.GetLegalMoves()[0]);

        fixture.ViewModel.Undo();

        Assert.Empty(fixture.ViewModel.Board.LastMovePoints);
    }

    [Fact]
    public void Снимок_знает_цвет_человека()
    {
        var fixture = BlackHumanFixture();

        Assert.False(fixture.ViewModel.Board.HumanIsWhite);
    }

    [Fact]
    public void Старт_без_хода_ИИ_ничего_не_запускает_когда_человек_Белыми()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);

        fixture.ViewModel.Start();

        Assert.False(fixture.ViewModel.IsAiThinking);
    }

    [Fact]
    public void Старт_запускает_ИИ_если_цвет_Чёрные_взят_из_настроек()
    {
        var settings = new MemorySettingsStore();
        settings.Save(new AppSettings("Short", "Novice", "Black", "Light"));
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, settings: settings);

        fixture.ViewModel.Start();

        Assert.True(fixture.ViewModel.IsAiThinking);
    }

    [Fact]
    public void Пропуск_хода_принимается_когда_ходов_нет()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.SelectedLevel = fixture.ViewModel.Levels[0];
        fixture.ViewModel.NewGame();
        fixture.ViewModel.LoadPosition(BlockedEntryPosition(), PlayerColor.White);
        fixture.ViewModel.Roll();

        Assert.True(fixture.ViewModel.CanPass);
    }

    [Fact]
    public async Task После_пропуска_очередь_переходит_к_ИИ()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.SelectedLevel = fixture.ViewModel.Levels[0];
        fixture.ViewModel.NewGame();
        fixture.ViewModel.LoadPosition(BlockedEntryPosition(), PlayerColor.White);
        fixture.ViewModel.Roll();

        fixture.ViewModel.Pass();
        await fixture.Dispatcher.WaitForPostAsync(AiWait);
        fixture.Dispatcher.RunAll();

        Assert.False(fixture.ViewModel.IsAiThinking && fixture.ViewModel.Game.CurrentPlayer == PlayerColor.White);
    }

    [Fact]
    public void Выбор_цвета_уведомляет_и_сохраняется_в_настройки()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);

        fixture.ViewModel.HumanColor = fixture.ViewModel.Colors.First(option => option.Color == PlayerColor.Black);

        Assert.Equal("Black", fixture.Settings.Load().Value.HumanColor);
    }

    /// <summary>Белая шашка на баре, а все пункты входа (19..24) закрыты чёрными: у Белых нет ни одного хода при любом броске.</summary>
    private static Board BlockedEntryPosition()
    {
        var board = Board.CreateEmpty().WithBar(PlayerColor.White, 1).WithPoint(Point.FromNumber(1), PlayerColor.White, 14);
        for (var number = 19; number <= 24; number++)
        {
            board = board.WithPoint(Point.FromNumber(number), PlayerColor.Black, 2);
        }

        return board.WithPoint(Point.FromNumber(7), PlayerColor.Black, 3);
    }
}
