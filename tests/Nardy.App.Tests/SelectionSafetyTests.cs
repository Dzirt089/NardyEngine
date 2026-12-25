using Nardy.App.Controls;
using Nardy.App.Tests.Support;
using Nardy.App.ViewModels;

namespace Nardy.App.Tests;

/// <summary>Защита от случайного хода при выборе другой шашки во всех режимах (спека 37).</summary>
public sealed class SelectionSafetyTests
{
    /// <summary>Белые на 24 и 20: с кубиком 4 шашка с 24 может пойти на 20, где стоит своя же шашка с ходом.</summary>
    private static Board TwoCheckersBoard() =>
        Board.CreateEmpty()
            .WithPoint(Point.FromNumber(24), PlayerColor.White, 1)
            .WithPoint(Point.FromNumber(20), PlayerColor.White, 1)
            .WithPoint(Point.FromNumber(12), PlayerColor.Black, 13);

    private static ViewModelFixture AiFixture()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, forceHumanColor: PlayerColor.White);
        fixture.ViewModel.LoadPosition(TwoCheckersBoard(), PlayerColor.White, Dice.Of(4, 6));
        return fixture;
    }

    [Fact]
    public void Тап_по_другой_своей_шашке_переключает_выбор_и_не_делает_ход()
    {
        var fixture = AiFixture();
        var start = fixture.ViewModel.Game.Board;
        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(24));

        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(20));

        Assert.Equal(20, fixture.ViewModel.Board.SelectedPoint);
        Assert.Equal(start, fixture.ViewModel.Game.Board);
    }

    [Fact]
    public void После_переключения_выбора_ход_идёт_от_новой_шашки()
    {
        var fixture = AiFixture();
        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(24));
        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(20));

        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(14));

        Assert.Equal(1, fixture.ViewModel.Game.Board.GetCheckers(Point.FromNumber(14), PlayerColor.White));
        Assert.Equal(1, fixture.ViewModel.Game.Board.GetCheckers(Point.FromNumber(24), PlayerColor.White));
        Assert.False(fixture.ViewModel.HasPendingMove);
    }

    [Fact]
    public void Тап_по_своей_шашке_на_цели_предлагает_подтвердить_ход_на_неё()
    {
        var fixture = AiFixture();
        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(24));
        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(20));

        Assert.True(fixture.ViewModel.HasPendingMove);
        Assert.Equal("Пойти 24→20", fixture.ViewModel.PendingMoveText);
    }

    [Fact]
    public void Подтверждение_переставляет_шашку_на_пункт_с_другой_своей_шашкой()
    {
        var fixture = AiFixture();
        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(24));
        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(20));

        fixture.ViewModel.PendingMoveCommand.Execute(null);

        Assert.Equal(2, fixture.ViewModel.Game.Board.GetCheckers(Point.FromNumber(20), PlayerColor.White));
        Assert.Equal(0, fixture.ViewModel.Game.Board.GetCheckers(Point.FromNumber(24), PlayerColor.White));
        Assert.False(fixture.ViewModel.HasPendingMove);
    }

    [Fact]
    public void Отложенный_ход_сбрасывается_при_выборе_другой_шашки()
    {
        var fixture = AiFixture();
        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(24));
        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(20));

        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(24));

        Assert.False(fixture.ViewModel.HasPendingMove);
        Assert.Equal(24, fixture.ViewModel.Board.SelectedPoint);
    }

    [Fact]
    public void Подтверждение_хода_на_свою_шашку_работает_в_партии_с_другом()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.OpenFriendGameCommand.Execute(null);
        fixture.ViewModel.PlayCommand.Execute(null);
        fixture.ViewModel.LoadPosition(TwoCheckersBoard(), PlayerColor.White, Dice.Of(4, 6));
        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(24));
        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(20));

        fixture.ViewModel.PendingMoveCommand.Execute(null);

        Assert.Equal(2, fixture.ViewModel.Game.Board.GetCheckers(Point.FromNumber(20), PlayerColor.White));
        Assert.False(fixture.ViewModel.HasPendingMove);
    }

    [Fact]
    public void Тап_по_своей_неходящей_шашке_выполняет_ход_на_неё()
    {
        // Шашка на 20 не может ходить: пункты 14 и 16 закрыты двумя чёрными; ход с 24 большой шестёркой тоже закрыт (18),
        // поэтому единственный легальный ход — 24→20 кубиком 4 на свою же неходящую шашку.
        var board = Board.CreateEmpty()
            .WithPoint(Point.FromNumber(24), PlayerColor.White, 1)
            .WithPoint(Point.FromNumber(20), PlayerColor.White, 1)
            .WithPoint(Point.FromNumber(14), PlayerColor.Black, 2)
            .WithPoint(Point.FromNumber(16), PlayerColor.Black, 2)
            .WithPoint(Point.FromNumber(18), PlayerColor.Black, 2)
            .WithPoint(Point.FromNumber(12), PlayerColor.Black, 9);
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, forceHumanColor: PlayerColor.White);
        fixture.ViewModel.LoadPosition(board, PlayerColor.White, Dice.Of(4, 6));
        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(24));

        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(20));

        Assert.Equal(2, fixture.ViewModel.Game.Board.GetCheckers(Point.FromNumber(20), PlayerColor.White));
    }

    [Fact]
    public void Тап_по_пустой_цели_выполняет_ход()
    {
        var board = Board.CreateEmpty()
            .WithPoint(Point.FromNumber(24), PlayerColor.White, 1)
            .WithPoint(Point.FromNumber(12), PlayerColor.Black, 14);
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, forceHumanColor: PlayerColor.White);
        fixture.ViewModel.LoadPosition(board, PlayerColor.White, Dice.Of(4, 6));
        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(24));

        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(20));

        Assert.Equal(1, fixture.ViewModel.Game.Board.GetCheckers(Point.FromNumber(20), PlayerColor.White));
        Assert.Null(fixture.ViewModel.Board.SelectedPoint);
    }

    [Fact]
    public void Повторный_тап_по_выбранной_шашке_оставляет_её_выбранной()
    {
        var fixture = AiFixture();
        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(24));

        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(24));

        Assert.Equal(24, fixture.ViewModel.Board.SelectedPoint);
    }

    [Fact]
    public void Тап_по_пустому_пункту_снимает_выбор()
    {
        var fixture = AiFixture();
        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(24));

        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(1));

        Assert.Null(fixture.ViewModel.Board.SelectedPoint);
    }

    [Fact]
    public void В_партии_с_другом_тап_по_другой_шашке_тоже_переключает_выбор()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.OpenFriendGameCommand.Execute(null);
        fixture.ViewModel.PlayCommand.Execute(null);
        fixture.ViewModel.LoadPosition(TwoCheckersBoard(), PlayerColor.White, Dice.Of(4, 6));
        var start = fixture.ViewModel.Game.Board;
        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(24));

        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(20));

        Assert.Equal(start, fixture.ViewModel.Game.Board);
        Assert.Equal(20, fixture.ViewModel.Board.SelectedPoint);
    }

    [Fact]
    public void Снятие_выбора_возвращает_истину_только_когда_был_выбор()
    {
        var fixture = AiFixture();
        var without = fixture.ViewModel.ClearSelectionIfAny();
        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(24));

        var cleared = fixture.ViewModel.ClearSelectionIfAny();

        Assert.True(!without && cleared && fixture.ViewModel.Board.SelectedPoint is null);
    }
}
