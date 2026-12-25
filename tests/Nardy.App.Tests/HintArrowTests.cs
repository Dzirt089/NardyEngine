using Nardy.App.ViewModels;

namespace Nardy.App.Tests;

/// <summary>Стрелки подсказок и последнего хода: слияние цепочек шагов одной шашки (спека 38).</summary>
public sealed class HintArrowTests
{
    [Fact]
    public void Цепочка_шагов_одной_шашки_сливается_в_одну_стрелку()
    {
        var arrows = new[] { new HintArrow(13, 9), new HintArrow(9, 5) };

        var chained = HintArrow.Chain(arrows);

        Assert.Equal(new[] { new HintArrow(13, 5) }, chained.ToArray());
    }

    [Fact]
    public void Разные_шашки_не_сливаются()
    {
        var arrows = new[] { new HintArrow(13, 9), new HintArrow(8, 4) };

        var chained = HintArrow.Chain(arrows);

        Assert.Equal(new[] { new HintArrow(13, 9), new HintArrow(8, 4) }, chained.ToArray());
    }

    [Fact]
    public void Ввод_с_бара_и_продолжение_сливаются_в_одну_стрелку()
    {
        var arrows = new[] { new HintArrow(HintArrow.Bar, 20), new HintArrow(20, 14) };

        var chained = HintArrow.Chain(arrows);

        Assert.Equal(new[] { new HintArrow(HintArrow.Bar, 14) }, chained.ToArray());
    }

    [Fact]
    public void Выброс_сливается_с_предыдущим_шагом()
    {
        var arrows = new[] { new HintArrow(20, 6), new HintArrow(6, HintArrow.Home) };

        var chained = HintArrow.Chain(arrows);

        Assert.Equal(new[] { new HintArrow(20, HintArrow.Home) }, chained.ToArray());
    }

    [Fact]
    public void Пустой_список_стрелок_даёт_пустой()
    {
        Assert.Empty(HintArrow.Chain(Array.Empty<HintArrow>()));
    }
}
