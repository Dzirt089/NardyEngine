using Nardy.App.Controls;

namespace Nardy.App.Tests;

/// <summary>Измеритель fps для отладочной сборки (спека 22, §6): среднее по окну кадров и сброс.</summary>
public sealed class FrameMeterTests
{
    [Fact]
    public void Пустой_метр_даёт_ноль_fps()
    {
        Assert.Equal(0, new FrameMeter().Fps);
    }

    [Fact]
    public void Шестьдесят_кадров_в_секунду_дают_около_60_fps()
    {
        var meter = new FrameMeter();
        for (var frame = 0; frame <= 60; frame++)
        {
            meter.Record(frame / 60.0);
        }

        Assert.InRange(meter.Fps, 59.0, 61.0);
    }

    [Fact]
    public void Тридцать_кадров_в_секунду_дают_около_30_fps()
    {
        var meter = new FrameMeter();
        for (var frame = 0; frame <= 60; frame++)
        {
            meter.Record(frame / 30.0);
        }

        Assert.InRange(meter.Fps, 29.0, 31.0);
    }

    [Fact]
    public void Текст_содержит_единицу_fps()
    {
        var meter = new FrameMeter();
        meter.Record(0);
        meter.Record(1 / 60.0);

        Assert.Contains("fps", meter.Text);
    }

    [Fact]
    public void Сброс_обнуляет_показания()
    {
        var meter = new FrameMeter();
        meter.Record(0);
        meter.Record(1 / 60.0);

        meter.Reset();

        Assert.Equal((0d, 0), (meter.Fps, meter.Frames));
    }
}
