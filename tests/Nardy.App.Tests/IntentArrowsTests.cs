using Nardy.App.Tests.Support;
using Nardy.App.ViewModels;

namespace Nardy.App.Tests;

/// <summary>Этап 44: стрелки намерения ИИ публикуются до применения хода и учитывают настройку.</summary>
public sealed class IntentArrowsTests
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(60);

    private static ViewModelFixture Fixture()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.SelectedLevel = fixture.ViewModel.Levels[0];
        fixture.ViewModel.NewGame();
        return fixture;
    }

    private static async Task WaitForAiTurnAsync(ViewModelFixture fixture)
    {
        for (var attempt = 0; attempt < 600 && fixture.ViewModel.Game.CurrentPlayer != PlayerColor.White; attempt++)
        {
            await fixture.Dispatcher.WaitForPostAsync(Wait);
            fixture.Dispatcher.RunAll();
        }

        fixture.Dispatcher.RunAll();
    }

    [Fact]
    public async Task Перед_ходом_ИИ_публикуется_снимок_со_стрелками_намерения()
    {
        var fixture = Fixture();
        var boards = new List<BoardSnapshot>();
        fixture.ViewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(MainViewModel.Board))
            {
                boards.Add(fixture.ViewModel.Board);
            }
        };

        fixture.PlayHumanTurn();
        await WaitForAiTurnAsync(fixture);

        var intent = boards.Where(board => board.PlannedArrows.Count > 0).ToList();
        Assert.NotEmpty(intent);
        Assert.All(intent, board => Assert.Empty(board.OpponentArrows));
        Assert.NotEmpty(fixture.ViewModel.Board.OpponentArrows);
        Assert.Empty(fixture.ViewModel.Board.PlannedArrows);
    }

    [Fact]
    public async Task Выключенная_настройка_скрывает_стрелки_намерения()
    {
        var fixture = Fixture();
        fixture.ViewModel.ShowOpponentArrows = false;
        var boards = new List<BoardSnapshot>();
        fixture.ViewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(MainViewModel.Board))
            {
                boards.Add(fixture.ViewModel.Board);
            }
        };

        fixture.PlayHumanTurn();
        await WaitForAiTurnAsync(fixture);

        Assert.Equal(PlayerColor.White, fixture.ViewModel.Game.CurrentPlayer);
        Assert.DoesNotContain(boards, board => board.PlannedArrows.Count > 0);
    }

    [Fact]
    public void Ход_человека_не_показывает_стрелки_намерения()
    {
        var viewModel = Fixture().ViewModel;

        viewModel.Roll();

        Assert.Empty(viewModel.Board.PlannedArrows);
    }
}
