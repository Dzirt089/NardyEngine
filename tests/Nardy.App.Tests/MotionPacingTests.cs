using Nardy.App.Controls;

namespace Nardy.App.Tests;

/// <summary>Темп анимаций: длительности полётов, паузы хода соперника, плавность и дуга подъёма (спека 16, §2).</summary>
public sealed class MotionPacingTests
{
    private const int MinOpponentFlightMs = 600;
    private const float Half = 0.5f;
    private const float Precision = 0.0001f;
    private const int Samples = 100;
    private const int PreviousFlightMs = 240;

    [Fact]
    public void Полёт_шашки_соперника_дольше_полёта_человека()
    {
        Assert.True(MotionPacing.FlightMs(byHuman: false) > MotionPacing.FlightMs(byHuman: true));
    }

    [Fact]
    public void Полёт_шашки_соперника_длится_не_меньше_600_мс()
    {
        Assert.True(MotionPacing.FlightMs(byHuman: false) >= MinOpponentFlightMs);
    }

    [Fact]
    public void Полёт_шашки_человека_длиннее_прежних_240_мс()
    {
        Assert.True(MotionPacing.FlightMs(byHuman: true) > PreviousFlightMs);
    }

    [Fact]
    public void Перед_первым_шагом_соперника_есть_пауза()
    {
        Assert.True(MotionPacing.PauseAfterDiceMs(byHuman: false) > 0);
    }

    [Fact]
    public void Между_шагами_соперника_есть_пауза()
    {
        Assert.True(MotionPacing.PauseBetweenStepsMs(byHuman: false) > 0);
    }

    [Fact]
    public void Ход_человека_идёт_без_пауз()
    {
        Assert.Equal(0, MotionPacing.PauseAfterDiceMs(byHuman: true) + MotionPacing.PauseBetweenStepsMs(byHuman: true));
    }

    [Fact]
    public void Перед_полётом_по_стрелкам_намерения_есть_пауза()
    {
        Assert.True(MotionPacing.IntentPauseMs(byHuman: false) > MotionPacing.PauseAfterDiceMs(byHuman: false));
    }

    [Fact]
    public void У_человека_нет_паузы_намерения()
    {
        Assert.Equal(0, MotionPacing.IntentPauseMs(byHuman: true));
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(0.5f, 0.5f)]
    [InlineData(1f, 1f)]
    [InlineData(-1f, 0f)]
    [InlineData(2f, 1f)]
    public void Плавность_сохраняет_начало_середину_и_конец(float time, float expected)
    {
        Assert.Equal(expected, MotionPacing.Ease(time), Precision);
    }

    [Fact]
    public void Плавность_монотонна()
    {
        var values = Enumerable.Range(0, Samples + 1).Select(step => MotionPacing.Ease((float)step / Samples)).ToList();

        Assert.True(values.Zip(values.Skip(1)).All(pair => pair.Second >= pair.First));
    }

    [Fact]
    public void Плавность_разгоняется_медленнее_линейной()
    {
        Assert.True(MotionPacing.Ease(0.1f) < 0.1f);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(1f)]
    public void Дуга_подъёма_у_краёв_нулевая(float time)
    {
        Assert.Equal(0f, MotionPacing.Arc(time), Precision);
    }

    [Fact]
    public void Дуга_подъёма_в_середине_максимальна()
    {
        Assert.Equal(1f, MotionPacing.Arc(Half), Precision);
    }

    [Fact]
    public void Дуга_подъёма_вне_диапазона_нулевая()
    {
        Assert.Equal(0f, MotionPacing.Arc(-Half) + MotionPacing.Arc(1f + Half), Precision);
    }
}
