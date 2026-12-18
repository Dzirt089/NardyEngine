using Nardy.App.Services;

namespace Nardy.App.Tests;

/// <summary>Ход одной шашкой на сумму кубиков (спека 17, §3.2).</summary>
public sealed class CompositeMovesTests
{
    private static readonly ShortRules Rules = new();

    private static Board Lone(int whitePoint) => Board.CreateEmpty()
        .WithPoint(Point.FromNumber(whitePoint), PlayerColor.White, 1)
        .WithPoint(Point.FromNumber(1), PlayerColor.Black, 2);

    private static IReadOnlyList<CompositeRoute> Routes(Board board, params int[] dice) =>
        CompositeMoves.FindRoutes(Rules, board, PlayerColor.White, dice, Point.FromNumber(20));

    [Fact]
    public void Одиночный_кубик_даёт_цель_на_своё_значение()
    {
        var targets = Routes(Lone(20), 3, 5).Select(route => route.TargetNumber);

        Assert.Contains(17, targets);
    }

    [Fact]
    public void Сумма_кубиков_даёт_дальнюю_цель()
    {
        var targets = Routes(Lone(20), 3, 5).Select(route => route.TargetNumber);

        Assert.Contains(12, targets);
    }

    [Fact]
    public void Дальняя_цель_достигается_за_два_шага()
    {
        var route = Routes(Lone(20), 3, 5).First(candidate => candidate.TargetNumber == 12);

        Assert.Equal(2, route.Steps.Count);
    }

    [Fact]
    public void Дубль_даёт_четыре_цели()
    {
        var targets = Routes(Lone(20), 4, 4, 4, 4).Select(route => route.TargetNumber).Order();

        Assert.Equal(new[] { 4, 8, 12, 16 }, targets);
    }

    [Fact]
    public void Закрытые_промежуточные_пункты_обрывают_цепочку()
    {
        var board = Lone(20)
            .WithPoint(Point.FromNumber(17), PlayerColor.Black, 2)
            .WithPoint(Point.FromNumber(15), PlayerColor.Black, 2);

        var targets = Routes(board, 3, 5).Select(route => route.TargetNumber);

        Assert.DoesNotContain(12, targets);
    }

    [Fact]
    public void Цепочка_проигрывается_в_партии_шаг_за_шагом()
    {
        var game = new GameState(Rules, Lone(20), PlayerColor.White);
        game.Roll(Dice.Of(3, 5));
        var route = Routes(Lone(20), 3, 5).First(candidate => candidate.TargetNumber == 12);

        var results = route.Steps.Select(game.ApplyMove).ToList();

        Assert.All(results, result => Assert.True(result.IsSuccess));
    }

    [Fact]
    public void Выход_в_дом_бывает_только_последним_шагом()
    {
        var board = Board.CreateEmpty()
            .WithPoint(Point.FromNumber(6), PlayerColor.White, 1)
            .WithHome(PlayerColor.White, 14)
            .WithPoint(Point.FromNumber(20), PlayerColor.Black, 2);

        var routes = CompositeMoves.FindRoutes(Rules, board, PlayerColor.White, new[] { 6, 5 }, Point.FromNumber(6));

        Assert.All(routes, route => Assert.DoesNotContain(route.Steps.SkipLast(1), step => step.IsBearOff));
    }
}
