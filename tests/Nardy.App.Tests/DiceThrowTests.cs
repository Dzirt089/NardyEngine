using Nardy.App.Controls;

namespace Nardy.App.Tests;

/// <summary>Кадры объёмного броска кубиков: чистая функция времени и итогового значения (спека 15, §4.1).</summary>
public sealed class DiceThrowTests
{
    private const int FinalValue = 5;
    private const int DoubleValue = 6;
    private const int PairCount = 2;
    private const int DoubleCount = 4;
    private const int MidThrowMs = 300;
    private const int EarlyMs = 100;
    private const int TumbleSampleMs = 160;
    private const int BeforeLandingMs = 20;
    private const int SampleStepMs = 16;

    private static DieFrame Frame(int index, int count, DieThrow side, int elapsedMs, int value = FinalValue) =>
        DiceRollAnimation.Frame(index, count, side, elapsedMs, value);

    [Fact]
    public void В_начале_броска_кубик_ещё_не_лёг()
    {
        Assert.False(Frame(0, PairCount, DieThrow.Human, 0).Settled);
    }

    [Fact]
    public void Кубик_человека_влетает_снизу()
    {
        Assert.True(Frame(0, PairCount, DieThrow.Human, 0).OffsetY > 0f);
    }

    [Fact]
    public void Кубик_соперника_влетает_сверху()
    {
        Assert.True(Frame(0, PairCount, DieThrow.Opponent, 0).OffsetY < 0f);
    }

    [Fact]
    public void Бросок_соперника_короче_броска_человека()
    {
        Assert.True(DiceRollAnimation.ThrowDurationMs(DieThrow.Opponent) < DiceRollAnimation.ThrowDurationMs(DieThrow.Human));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void В_конце_броска_кубик_лежит_гранью_результата(bool human)
    {
        var side = human ? DieThrow.Human : DieThrow.Opponent;

        Assert.Equal(DieFrame.Rest(FinalValue), Frame(0, PairCount, side, DiceRollAnimation.ThrowDurationMs(side)));
    }

    [Fact]
    public void Дубль_все_четыре_кубика_ложатся_гранью_результата()
    {
        var end = DiceRollAnimation.ThrowDurationMs(DieThrow.Human);

        Assert.All(Enumerable.Range(0, DoubleCount), index => Assert.Equal(DieFrame.Rest(DoubleValue), Frame(index, DoubleCount, DieThrow.Human, end, DoubleValue)));
    }

    [Fact]
    public void В_середине_броска_кубик_ещё_в_движении()
    {
        var frame = Frame(0, PairCount, DieThrow.Human, MidThrowMs);

        Assert.True(frame.OffsetY != 0f || frame.RotationDeg != 0f || frame.Lift != 0f);
    }

    [Fact]
    public void Кадры_броска_конечны_и_грани_допустимы()
    {
        var frames = new List<DieFrame>();
        foreach (var side in new[] { DieThrow.Human, DieThrow.Opponent })
        {
            for (var elapsed = 0; elapsed <= DiceRollAnimation.ThrowDurationMs(side); elapsed += SampleStepMs)
            {
                for (var index = 0; index < DoubleCount; index++)
                {
                    frames.Add(Frame(index, DoubleCount, side, elapsed));
                }
            }
        }

        Assert.All(frames, frame => Assert.True(
            float.IsFinite(frame.OffsetX) && float.IsFinite(frame.OffsetY) && float.IsFinite(frame.Lift)
            && float.IsFinite(frame.RotationDeg) && float.IsFinite(frame.Tumble)
            && frame.Lift >= 0f && frame.Face is >= 1 and <= 6));
    }

    [Fact]
    public void Во_время_кувырка_грань_меняется()
    {
        Assert.NotEqual(Frame(0, PairCount, DieThrow.Human, 0).Face, Frame(0, PairCount, DieThrow.Human, TumbleSampleMs).Face);
    }

    [Fact]
    public void Перед_посадкой_видна_грань_результата()
    {
        var almost = DiceRollAnimation.ThrowDurationMs(DieThrow.Human) - BeforeLandingMs;

        Assert.Equal(FinalValue, Frame(0, PairCount, DieThrow.Human, almost).Face);
    }

    [Fact]
    public void Кубики_дубля_летят_разными_траекториями()
    {
        Assert.NotEqual(Frame(0, DoubleCount, DieThrow.Human, EarlyMs), Frame(1, DoubleCount, DieThrow.Human, EarlyMs));
    }

    [Fact]
    public void Отрицательное_время_даёт_начальный_кадр()
    {
        Assert.Equal(Frame(0, PairCount, DieThrow.Human, 0), Frame(0, PairCount, DieThrow.Human, -SampleStepMs));
    }

    [Fact]
    public void При_уменьшенных_анимациях_бросок_мгновенный()
    {
        Assert.Equal(0, DiceRollAnimation.ThrowDurationMs(DieThrow.Human, reduceMotion: true));
    }

    [Fact]
    public void Бросок_с_новым_номером_и_теми_же_значениями_запускается()
    {
        Assert.True(DiceRollAnimation.ShouldStart(previousRollId: 1, rollId: 2, diceCount: PairCount));
    }

    [Fact]
    public void Тот_же_номер_броска_не_перезапускает_анимацию()
    {
        Assert.False(DiceRollAnimation.ShouldStart(previousRollId: 2, rollId: 2, diceCount: PairCount));
    }

    [Fact]
    public void Без_кубиков_бросок_не_запускается()
    {
        Assert.False(DiceRollAnimation.ShouldStart(previousRollId: 1, rollId: 2, diceCount: 0));
    }
}
