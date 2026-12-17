using Nardy.App.Controls;
using Nardy.App.ViewModels;
using SkiaSharp;

namespace Nardy.App.Tests;

public sealed class AnimationTests
{
    private const int Width = 1100;
    private const int Height = 660;

    private static BoardSnapshot Snap(
        (int Point, int Count)[] white,
        (int Point, int Count)[] black,
        int whiteBar = 0,
        int blackBar = 0,
        int whiteHome = 0,
        int blackHome = 0,
        int[]? dice = null)
    {
        var whiteCounts = new int[Point.Count];
        var blackCounts = new int[Point.Count];
        foreach (var (point, count) in white)
        {
            whiteCounts[point - 1] = count;
        }

        foreach (var (point, count) in black)
        {
            blackCounts[point - 1] = count;
        }

        var diceViews = (dice ?? Array.Empty<int>()).Select(value => new DieView(value, false)).ToList().AsReadOnly();
        return new BoardSnapshot(
            whiteCounts,
            blackCounts,
            whiteBar,
            blackBar,
            whiteHome,
            blackHome,
            diceViews,
            null,
            false,
            Array.Empty<int>(),
            false,
            Array.Empty<int>(),
            true);
    }

    [Fact]
    public void Полёт_шашки_строится_по_разнице_снимков()
    {
        var from = Snap([(24, 1)], []);
        var to = Snap([(22, 1)], []);

        var steps = BoardMotion.BuildSteps(from, to);

        var step = Assert.Single(steps);
        Assert.True(step.Flight.IsWhite);
        Assert.Equal(FlightEndpoint.Point(24, 0), step.Flight.From);
        Assert.Equal(FlightEndpoint.Point(22, 0), step.Flight.To);
        Assert.Equal(0, step.DrawSnapshot.WhiteCheckers[23]);
        Assert.Equal(0, step.DrawSnapshot.WhiteCheckers[21]);
        Assert.Equal(1, step.AfterSnapshot.WhiteCheckers[21]);
    }

    [Fact]
    public void Выбитая_шашка_летит_на_бар()
    {
        var from = Snap([(19, 1)], [(17, 1)]);
        var to = Snap([], [(19, 1)], whiteBar: 1);

        var steps = BoardMotion.BuildSteps(from, to);

        Assert.Contains(steps, step => step.Flight.IsWhite
            && step.Flight.From == FlightEndpoint.Point(19, 0)
            && step.Flight.To == FlightEndpoint.Bar);
        Assert.Contains(steps, step => !step.Flight.IsWhite
            && step.Flight.From == FlightEndpoint.Point(17, 0)
            && step.Flight.To == FlightEndpoint.Point(19, 0));
    }

    [Fact]
    public void Ход_ИИ_из_нескольких_шагов_даёт_несколько_полётов()
    {
        var from = Snap([], [(19, 1), (17, 1), (15, 1)]);
        var to = Snap([], [(18, 1), (16, 1), (14, 1)]);

        var steps = BoardMotion.BuildSteps(from, to);

        Assert.Equal(3, steps.Count);
        Assert.False(steps[0].Flight.IsWhite);
        Assert.Equal(1, steps[^1].AfterSnapshot.BlackCheckers[13]);
    }

    [Fact]
    public void Одинаковые_снимки_не_дают_шагов()
    {
        var snapshot = Snap([(24, 2)], [(1, 2)]);

        var steps = BoardMotion.BuildSteps(snapshot, snapshot with { });

        Assert.Empty(steps);
    }

    [Fact]
    public void Ввод_с_бара_начинается_с_бара()
    {
        var from = Snap([], [], whiteBar: 1);
        var to = Snap([(24, 1)], []);

        var step = Assert.Single(BoardMotion.BuildSteps(from, to));

        Assert.Equal(FlightEndpoint.Bar, step.Flight.From);
        Assert.Equal(FlightEndpoint.Point(24, 0), step.Flight.To);
    }

    [Fact]
    public void Выброс_шашки_летит_в_дом()
    {
        var from = Snap([(1, 1)], []);
        var to = Snap([], [], whiteHome: 1);

        var step = Assert.Single(BoardMotion.BuildSteps(from, to));

        Assert.Equal(FlightEndpoint.Home, step.Flight.To);
        Assert.Equal(1, step.AfterSnapshot.WhiteHome);
    }

    [Fact]
    public void Во_время_броска_грани_кубиков_меняются_и_остаются_допустимыми()
    {
        var snapshot = Snap([], [], dice: [3, 5]);
        var first = DiceRollAnimation.FrameDice(snapshot, 0);
        var second = DiceRollAnimation.FrameDice(snapshot, 160);

        Assert.NotNull(first);
        Assert.NotNull(second);
        Assert.Equal(2, first!.Count);
        Assert.NotEqual(first[0].Value, second![0].Value);
        Assert.All(first.Concat(second), die => Assert.InRange(die.Value, 1, 6));
    }

    [Fact]
    public void После_окончания_броска_показываются_реальные_грани()
    {
        var snapshot = Snap([], [], dice: [3, 5]);

        Assert.Null(DiceRollAnimation.FrameDice(snapshot, DiceRollAnimation.DurationMs));
    }

    [Fact]
    public void Без_кубиков_анимация_броска_не_запускается()
    {
        Assert.Null(DiceRollAnimation.FrameDice(Snap([], []), 0));
    }

    [Fact]
    public void Летящая_шашка_рисуется_в_середине_пути()
    {
        var layout = new BoardLayout(Width, Height);
        var from = TopStackCenter(layout, 13);
        var to = TopStackCenter(layout, 24);
        var flight = new CheckerFlight(false, FlightEndpoint.Point(13, 0), FlightEndpoint.Point(24, 0), 0.5f);
        using var bitmap = new SKBitmap(Width, Height);
        using var canvas = new SKCanvas(bitmap);
        BoardPainter.Paint(canvas, Width, Height, BoardSnapshot.Empty, BoardPalette.Light, flight);
        canvas.Flush();

        var mid = bitmap.GetPixel((int)((from.X + to.X) / 2), (int)from.Y);

        Assert.True(mid.Red < 90);
    }

    private static SKPoint TopStackCenter(BoardLayout layout, int point)
    {
        var column = layout.PointColumn(point);
        return new SKPoint(column.MidX, column.Top + layout.CheckerRadius);
    }
}
