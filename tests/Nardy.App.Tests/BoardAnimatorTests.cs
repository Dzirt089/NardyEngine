using Nardy.App.Controls;
using Nardy.App.ViewModels;

namespace Nardy.App.Tests;

/// <summary>Часы анимаций доски без Avalonia: бросок, полёты, их порядок и сбросы (спека 15, §4.3).</summary>
public sealed class BoardAnimatorTests
{
    private const int HalfThrowMs = 200;

    private static BoardSnapshot Board(int whitePoint, int[] dice, long rollId, bool byHuman = true)
    {
        var white = new int[Point.Count];
        white[whitePoint - 1] = 1;
        var views = dice.Select(value => new DieView(value, false)).ToList().AsReadOnly();
        return new BoardSnapshot(
            white,
            new int[Point.Count],
            0,
            0,
            0,
            0,
            views,
            null,
            false,
            Array.Empty<int>(),
            false,
            Array.Empty<int>(),
            true)
        { RollId = rollId, RollByHuman = byHuman };
    }

    private static BoardSnapshot TwoCheckers(int first, int second, int[] dice, long rollId, bool byHuman)
    {
        var white = new int[Point.Count];
        white[first - 1]++;
        white[second - 1]++;
        return Board(first, dice, rollId, byHuman) with { WhiteCheckers = Array.AsReadOnly(white) };
    }

    private static BoardSnapshot WithUsedFirstDie(BoardSnapshot snapshot) => snapshot with
    {
        Dice = snapshot.Dice.Select((die, index) => index == 0 ? die with { Used = true } : die).ToList().AsReadOnly(),
    };

    private static int OpponentLandingMs => DiceRollAnimation.ThrowDurationMs(DieThrow.Opponent) + MotionPacing.PauseAfterDiceMs(byHuman: false);

    private static BoardAnimator Started(BoardSnapshot first, bool reduceMotion = false)
    {
        var animator = new BoardAnimator { ReduceMotion = reduceMotion };
        animator.SetTarget(first);
        return animator;
    }

    [Fact]
    public void Первый_снимок_показывается_без_анимации()
    {
        var animator = Started(Board(24, [3, 5], rollId: 1));

        Assert.False(animator.IsActive);
    }

    [Fact]
    public void Новый_бросок_запускает_анимацию_кубиков()
    {
        var animator = Started(Board(24, [], rollId: 0));

        animator.SetTarget(Board(24, [3, 5], rollId: 1));

        Assert.NotNull(animator.DiceThrow);
    }

    [Fact]
    public void Бросок_с_теми_же_значениями_и_новым_номером_анимируется()
    {
        var animator = Started(Board(24, [3, 5], rollId: 1));

        animator.SetTarget(Board(24, [3, 5], rollId: 2, byHuman: false));

        Assert.NotNull(animator.DiceThrow);
    }

    [Fact]
    public void Бросок_соперника_летит_со_стороны_соперника()
    {
        var animator = Started(Board(24, [], rollId: 0));

        animator.SetTarget(Board(24, [3, 5], rollId: 1, byHuman: false));

        Assert.Equal(DieThrow.Opponent, animator.DiceThrow!.Value.Side);
    }

    [Fact]
    public void После_длительности_броска_анимация_останавливается()
    {
        var animator = Started(Board(24, [], rollId: 0));
        animator.SetTarget(Board(24, [3, 5], rollId: 1));

        animator.Advance(DiceRollAnimation.ThrowDurationMs(DieThrow.Human));

        Assert.False(animator.IsActive);
    }

    [Fact]
    public void Время_броска_накапливается()
    {
        var animator = Started(Board(24, [], rollId: 0));
        animator.SetTarget(Board(24, [3, 5], rollId: 1));

        animator.Advance(HalfThrowMs);

        Assert.Equal(HalfThrowMs, animator.DiceThrow!.Value.ElapsedMs);
    }

    [Fact]
    public void Полёт_шашки_ждёт_посадки_кубиков()
    {
        var animator = Started(Board(24, [], rollId: 0));
        animator.SetTarget(Board(24, [3, 5], rollId: 1, byHuman: false));

        animator.SetTarget(Board(21, [3, 5], rollId: 1, byHuman: false));
        animator.Advance(HalfThrowMs);

        Assert.Null(animator.Flight);
    }

    [Fact]
    public void Пока_кубики_катятся_шашка_стоит_на_прежнем_месте()
    {
        var animator = Started(Board(24, [], rollId: 0));
        animator.SetTarget(Board(24, [3, 5], rollId: 1, byHuman: false));

        animator.SetTarget(Board(21, [3, 5], rollId: 1, byHuman: false));

        Assert.Equal(1, animator.Display.WhiteCheckers[23]);
    }

    [Fact]
    public void После_посадки_кубиков_и_паузы_начинается_полёт_шашки()
    {
        // Спека 16, §2: между посадкой кубиков соперника и первым полётом — пауза.
        var animator = Started(Board(24, [], rollId: 0));
        animator.SetTarget(Board(24, [3, 5], rollId: 1, byHuman: false));
        animator.SetTarget(Board(21, [3, 5], rollId: 1, byHuman: false));

        animator.Advance(OpponentLandingMs);

        Assert.NotNull(animator.Flight);
    }

    [Fact]
    public void Полёт_без_нового_броска_начинается_сразу()
    {
        var animator = Started(Board(24, [3, 5], rollId: 1));

        animator.SetTarget(Board(21, [5], rollId: 1));

        Assert.NotNull(animator.Flight);
    }

    [Fact]
    public void После_полёта_показывается_целевой_снимок()
    {
        var animator = Started(Board(24, [3, 5], rollId: 1));
        var target = Board(21, [5], rollId: 1);
        animator.SetTarget(target);

        animator.Advance(MotionPacing.FlightMs(byHuman: true));

        Assert.Same(target, animator.Display);
    }

    [Fact]
    public void При_уменьшенных_анимациях_итог_показывается_сразу()
    {
        var animator = Started(Board(24, [], rollId: 0), reduceMotion: true);
        var target = Board(21, [3, 5], rollId: 1);

        animator.SetTarget(target);

        Assert.Same(target, animator.Display);
    }

    [Fact]
    public void При_уменьшенных_анимациях_часы_не_запускаются()
    {
        var animator = Started(Board(24, [], rollId: 0), reduceMotion: true);

        animator.SetTarget(Board(21, [3, 5], rollId: 1));

        Assert.False(animator.IsActive);
    }

    [Fact]
    public void Сброс_во_время_броска_показывает_покой()
    {
        var animator = Started(Board(24, [], rollId: 0));
        animator.SetTarget(Board(21, [3, 5], rollId: 1));

        animator.Settle();

        Assert.False(animator.IsActive);
    }

    [Fact]
    public void Сброс_показывает_целевой_снимок()
    {
        var animator = Started(Board(24, [], rollId: 0));
        var target = Board(21, [3, 5], rollId: 1);
        animator.SetTarget(target);

        animator.Settle();

        Assert.Same(target, animator.Display);
    }

    [Fact]
    public void Снимок_без_кубиков_с_новым_номером_обрывает_бросок()
    {
        var animator = Started(Board(24, [], rollId: 0));
        animator.SetTarget(Board(24, [3, 5], rollId: 1));

        animator.SetTarget(Board(24, [], rollId: 2));

        Assert.Null(animator.DiceThrow);
    }

    [Fact]
    public void Снимок_без_кубиков_после_того_же_броска_не_обрывает_бросок()
    {
        var animator = Started(Board(24, [], rollId: 0));
        animator.SetTarget(Board(24, [3, 5], rollId: 1, byHuman: false));

        animator.SetTarget(Board(24, [], rollId: 1, byHuman: false));

        Assert.NotNull(animator.DiceThrow);
    }

    [Fact]
    public void Полёт_ИИ_ждёт_посадки_кубиков_при_снимке_без_кубиков()
    {
        var animator = Started(Board(24, [], rollId: 0));
        animator.SetTarget(Board(24, [3, 5], rollId: 1, byHuman: false));
        animator.SetTarget(Board(21, [], rollId: 1, byHuman: false));

        animator.Advance(HalfThrowMs);

        Assert.Null(animator.Flight);
    }

    [Fact]
    public void После_посадки_кубиков_и_паузы_полёт_ИИ_начинается_при_снимке_без_кубиков()
    {
        var animator = Started(Board(24, [], rollId: 0));
        animator.SetTarget(Board(24, [3, 5], rollId: 1, byHuman: false));
        animator.SetTarget(Board(21, [], rollId: 1, byHuman: false));

        animator.Advance(OpponentLandingMs);

        Assert.NotNull(animator.Flight);
    }

    [Fact]
    public void Во_время_броска_ИИ_кубики_видны_даже_если_снимок_хода_уже_без_них()
    {
        var animator = Started(Board(24, [], rollId: 0));
        animator.SetTarget(Board(24, [3, 5], rollId: 1, byHuman: false));
        animator.SetTarget(Board(21, [], rollId: 1, byHuman: false));
        animator.Advance(HalfThrowMs);

        Assert.Equal(2, animator.Display.Dice.Count);
    }

    [Fact]
    public void После_броска_ИИ_и_полёта_показывается_целевой_снимок()
    {
        var animator = Started(Board(24, [], rollId: 0));
        animator.SetTarget(Board(24, [3, 5], rollId: 1, byHuman: false));
        var target = Board(21, [], rollId: 1, byHuman: false);
        animator.SetTarget(target);

        animator.Advance(OpponentLandingMs);
        animator.Advance(MotionPacing.FlightMs(byHuman: false));

        Assert.Same(target, animator.Display);
    }

    [Fact]
    public void Сразу_после_посадки_кубиков_соперника_шашка_ещё_не_летит()
    {
        var animator = Started(Board(24, [], rollId: 0));
        animator.SetTarget(Board(24, [3, 5], rollId: 1, byHuman: false));
        animator.SetTarget(Board(21, [], rollId: 1, byHuman: false));

        animator.Advance(OpponentLandingMs - 1);

        Assert.Null(animator.Flight);
    }

    [Fact]
    public void Во_время_паузы_после_посадки_кубики_соперника_видны()
    {
        var animator = Started(Board(24, [], rollId: 0));
        animator.SetTarget(Board(24, [3, 5], rollId: 1, byHuman: false));
        animator.SetTarget(Board(21, [], rollId: 1, byHuman: false));

        animator.Advance(OpponentLandingMs - 1);

        Assert.Equal(2, animator.Display.Dice.Count);
    }

    [Fact]
    public void Во_время_паузы_после_посадки_шашка_стоит_на_прежнем_месте()
    {
        var animator = Started(Board(24, [], rollId: 0));
        animator.SetTarget(Board(24, [3, 5], rollId: 1, byHuman: false));
        animator.SetTarget(Board(21, [], rollId: 1, byHuman: false));

        animator.Advance(OpponentLandingMs - 1);

        Assert.Equal(1, animator.Display.WhiteCheckers[23]);
    }

    [Fact]
    public void Полёт_шашки_соперника_идёт_дольше_полёта_человека()
    {
        var animator = Started(Board(24, [], rollId: 0));
        animator.SetTarget(Board(24, [3, 5], rollId: 1, byHuman: false));
        animator.SetTarget(Board(21, [], rollId: 1, byHuman: false));
        animator.Advance(OpponentLandingMs);

        animator.Advance(MotionPacing.FlightMs(byHuman: true));

        Assert.NotNull(animator.Flight);
    }

    [Fact]
    public void Между_шагами_соперника_шашка_не_летит()
    {
        var animator = Started(TwoCheckers(24, 13, [], rollId: 0, byHuman: false));
        animator.SetTarget(TwoCheckers(24, 13, [3, 5], rollId: 1, byHuman: false));
        animator.SetTarget(TwoCheckers(21, 8, [], rollId: 1, byHuman: false));
        animator.Advance(OpponentLandingMs);

        animator.Advance(MotionPacing.FlightMs(byHuman: false));

        Assert.Null(animator.Flight);
    }

    [Fact]
    public void После_паузы_между_шагами_соперника_летит_вторая_шашка()
    {
        var animator = Started(TwoCheckers(24, 13, [], rollId: 0, byHuman: false));
        animator.SetTarget(TwoCheckers(24, 13, [3, 5], rollId: 1, byHuman: false));
        animator.SetTarget(TwoCheckers(21, 8, [], rollId: 1, byHuman: false));
        animator.Advance(OpponentLandingMs);

        animator.Advance(MotionPacing.FlightMs(byHuman: false) + MotionPacing.PauseBetweenStepsMs(byHuman: false));

        Assert.NotNull(animator.Flight);
    }

    [Fact]
    public void Ход_соперника_целиком_заканчивается_целевым_снимком()
    {
        var animator = Started(TwoCheckers(24, 13, [], rollId: 0, byHuman: false));
        animator.SetTarget(TwoCheckers(24, 13, [3, 5], rollId: 1, byHuman: false));
        var target = TwoCheckers(21, 8, [], rollId: 1, byHuman: false);
        animator.SetTarget(target);

        animator.Advance(OpponentLandingMs + (2 * MotionPacing.FlightMs(byHuman: false)) + MotionPacing.PauseBetweenStepsMs(byHuman: false));

        Assert.Same(target, animator.Display);
    }

    [Fact]
    public void Снимок_с_тем_же_броском_во_время_броска_обновляет_кубики()
    {
        var animator = Started(Board(24, [], rollId: 0));
        var rolled = Board(24, [3, 5], rollId: 1);
        animator.SetTarget(rolled);

        animator.SetTarget(WithUsedFirstDie(rolled));

        Assert.True(animator.Display.Dice[0].Used);
    }

    [Fact]
    public void Бросок_ИИ_доигрывается_если_ход_оказывается_пропуском()
    {
        var animator = Started(Board(24, [], rollId: 0));
        animator.SetTarget(Board(24, [3, 5], rollId: 1, byHuman: false));

        animator.SetTarget(Board(24, [], rollId: 1, byHuman: false));

        Assert.NotNull(animator.DiceThrow);
    }
}
