using Nardy.App.Controls;
using Nardy.App.ViewModels;

namespace Nardy.App.Tests;

/// <summary>Жест перетаскивания шашки (спека 21, §3): порог сдвига, источник — выбранная шашка или бар, цель — по отпусканию.</summary>
public sealed class BoardDragTests
{
    private const float Width = 600;
    private const float Height = 400;

    private static BoardSnapshot Selected(int point) => BoardSnapshot.Empty with { SelectedPoint = point };

    private static (double X, double Y) PointCenter(BoardLayout layout, int number)
    {
        var rect = layout.PointColumn(number);
        return (rect.MidX, rect.MidY);
    }

    [Fact]
    public void Сдвиг_меньше_порога_не_запускает_перетаскивание()
    {
        var drag = new BoardDrag();
        drag.Press(BoardHit.OfPoint(13), 100, 100, Selected(13));

        drag.Move(104, 104);

        Assert.False(drag.IsActive);
    }

    [Fact]
    public void Сдвиг_дальше_порога_запускает_перетаскивание()
    {
        var drag = new BoardDrag();
        drag.Press(BoardHit.OfPoint(13), 100, 100, Selected(13));

        drag.Move(120, 100);

        Assert.True(drag.IsActive);
    }

    [Fact]
    public void Нажатие_на_не_выбранную_точку_не_готовит_перетаскивание()
    {
        var drag = new BoardDrag();

        var armed = drag.Press(BoardHit.OfPoint(8), 100, 100, Selected(13));

        Assert.False(armed);
    }

    [Fact]
    public void Нажатие_на_выбранный_бар_готовит_перетаскивание()
    {
        var drag = new BoardDrag();

        var armed = drag.Press(BoardHit.Bar, 100, 100, BoardSnapshot.Empty with { BarSelected = true });

        Assert.True(armed);
    }

    [Fact]
    public void Отпускание_над_целью_возвращает_пункт_доски()
    {
        var layout = new BoardLayout(Width, Height);
        var (startX, startY) = PointCenter(layout, 13);
        var (endX, endY) = PointCenter(layout, 21);
        var drag = new BoardDrag();
        drag.Press(BoardHit.OfPoint(13), startX, startY, Selected(13));
        drag.Move(endX, endY);

        var hit = drag.Release(endX, endY, layout);

        Assert.Equal(21, hit?.PointNumber);
    }

    [Fact]
    public void Отпускание_без_сдвига_цели_не_даёт()
    {
        var layout = new BoardLayout(Width, Height);
        var (startX, startY) = PointCenter(layout, 13);
        var (endX, endY) = PointCenter(layout, 21);
        var drag = new BoardDrag();
        drag.Press(BoardHit.OfPoint(13), startX, startY, Selected(13));

        var hit = drag.Release(endX, endY, layout);

        Assert.Null(hit);
    }

    [Fact]
    public void Отпускание_вне_доски_цели_не_даёт()
    {
        var layout = new BoardLayout(Width, Height);
        var (startX, startY) = PointCenter(layout, 13);
        var drag = new BoardDrag();
        drag.Press(BoardHit.OfPoint(13), startX, startY, Selected(13));
        drag.Move(Width + 20, Height + 20);

        var hit = drag.Release(Width + 20, Height + 20, layout);

        Assert.Null(hit);
    }

    [Fact]
    public void Сброс_выключает_перетаскивание()
    {
        var drag = new BoardDrag();
        drag.Press(BoardHit.OfPoint(13), 100, 100, Selected(13));
        drag.Move(130, 100);

        drag.Reset();

        Assert.False(drag.IsActive);
    }
}
