using Nardy.App.Services;
using Nardy.App.Tests.Support;
using Nardy.App.ViewModels;

namespace Nardy.App.Tests;

/// <summary>Журнал ходов партии (спека 21, §2): одна строка на ход стороны, отмена и новая партия журнал не портят.</summary>
public sealed class MoveLogTests
{
    private static readonly TimeSpan AiWait = TimeSpan.FromSeconds(60);

    private static ViewModelFixture ManualFixture()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.SelectedLevel = fixture.ViewModel.Levels[0];
        fixture.ViewModel.NewGame();
        return fixture;
    }

    private static List<string> PlayAllSteps(MainViewModel viewModel)
    {
        var played = new List<string>();
        while (viewModel.Game.CurrentPlayer == viewModel.HumanPlayer && viewModel.Game.GetLegalMoves() is { Count: > 0 } legal)
        {
            played.Add(legal[0].ToString());
            viewModel.PlayMove(legal[0]);
        }

        return played;
    }

    [Fact]
    public void Ход_человека_попадает_в_журнал_при_завершении_хода()
    {
        var fixture = ManualFixture();
        fixture.ViewModel.Roll();
        var played = PlayAllSteps(fixture.ViewModel);

        fixture.ViewModel.EndTurn();

        Assert.Equal("1. Белые: " + string.Join(", ", played), fixture.ViewModel.MoveLog[0]);
    }

    [Fact]
    public async Task Ход_соперника_дописывает_вторую_строку()
    {
        var fixture = ManualFixture();
        fixture.ViewModel.Roll();
        PlayAllSteps(fixture.ViewModel);
        fixture.ViewModel.EndTurn();
        await fixture.Dispatcher.WaitForPostAsync(AiWait);
        fixture.Dispatcher.RunAll();

        Assert.StartsWith("2. Чёрные: ", fixture.ViewModel.MoveLog[1]);
    }

    [Fact]
    public void Отмена_хода_не_оставляет_строки_в_журнале()
    {
        var fixture = ManualFixture();
        fixture.ViewModel.Roll();
        fixture.ViewModel.PlayMove(fixture.ViewModel.Game.GetLegalMoves()[0]);

        fixture.ViewModel.Undo();

        Assert.Empty(fixture.ViewModel.MoveLog);
    }

    [Fact]
    public void Пропуск_человека_записывается_в_журнал()
    {
        var fixture = ManualFixture();
        fixture.ViewModel.LoadPosition(BlockedEntryPosition(), PlayerColor.White);
        fixture.ViewModel.Roll();

        fixture.ViewModel.Pass();

        Assert.Equal("1. Белые: пропуск", fixture.ViewModel.MoveLog[0]);
    }

    [Fact]
    public void Победный_шаг_попадает_в_журнал_без_подтверждения()
    {
        var fixture = ManualFixture();
        var board = Board.CreateEmpty()
            .WithPoint(Point.FromNumber(1), PlayerColor.White, 1)
            .WithHome(PlayerColor.White, 14)
            .WithPoint(Point.FromNumber(20), PlayerColor.Black, 2);
        fixture.ViewModel.LoadPosition(board, PlayerColor.White, Dice.Of(1, 2));

        var played = PlayAllSteps(fixture.ViewModel);

        Assert.Equal("1. Белые: " + string.Join(", ", played), fixture.ViewModel.MoveLog[0]);
    }

    [Fact]
    public void Новая_партия_очищает_журнал()
    {
        var fixture = ManualFixture();
        fixture.ViewModel.Roll();
        PlayAllSteps(fixture.ViewModel);
        fixture.ViewModel.EndTurn();

        fixture.ViewModel.NewGame();

        Assert.Empty(fixture.ViewModel.MoveLog);
    }

    [Fact]
    public void Законченный_ход_делает_журнал_видимым()
    {
        var fixture = ManualFixture();
        fixture.ViewModel.Roll();
        PlayAllSteps(fixture.ViewModel);

        fixture.ViewModel.EndTurn();

        Assert.True(fixture.ViewModel.HasMoveLog);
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
