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

    private static BoardSnapshot WithHighlights(BoardSnapshot snapshot, params int[] movable) => snapshot with
    {
        SelectedPoint = movable.Length > 0 ? movable[0] : null,
        BarSelected = true,
        TargetPoints = Array.AsReadOnly(movable),
        HomeIsTarget = true,
        MovablePoints = Array.AsReadOnly(movable),
        BarMovable = true,
    };

    private static BoardSnapshot HitPosition(bool afterHit, int whitePoint = 17, int? selectedPoint = null, int[]? dice = null)
    {
        var white = new int[Point.Count];
        var black = new int[Point.Count];
        if (afterHit)
        {
            white[whitePoint - 1] = 1;
        }
        else
        {
            white[18] = 1;
            black[16] = 1;
        }

        var views = (dice ?? [2, 2, 2, 2]).Select(value => new DieView(value, false)).ToList().AsReadOnly();
        return new BoardSnapshot(
            white,
            black,
            0,
            afterHit ? 1 : 0,
            0,
            0,
            views,
            selectedPoint,
            false,
            Array.Empty<int>(),
            false,
            Array.Empty<int>(),
            true)
        { RollId = 1, RollByHuman = true };
    }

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
    [Fact]
    public void Новый_бросок_вместе_с_ходом_сначала_показывает_полёт_шашки()
    {
        // Спека 17, §3.1: последний шаг человека и бросок соперника в одном снимке — сначала полёт, потом кубики.
        var animator = Started(Board(24, [3], rollId: 1));

        animator.SetTarget(Board(21, [6, 2], rollId: 2, byHuman: false));

        Assert.NotNull(animator.Flight);
    }

    [Fact]
    public void Новый_бросок_вместе_с_ходом_не_катит_кубики_во_время_полёта()
    {
        var animator = Started(Board(24, [3], rollId: 1));

        animator.SetTarget(Board(21, [6, 2], rollId: 2, byHuman: false));

        Assert.Null(animator.DiceThrow);
    }

    [Fact]
    public void Полёт_перед_новым_броском_идёт_в_темпе_прошлого_хода()
    {
        var animator = Started(Board(24, [3], rollId: 1));
        animator.SetTarget(Board(21, [6, 2], rollId: 2, byHuman: false));

        animator.Advance(MotionPacing.FlightMs(byHuman: true));

        Assert.Equal(1, animator.Display.WhiteCheckers[20]);
    }

    [Fact]
    public void После_посадки_шашки_катятся_кубики_нового_броска()
    {
        var animator = Started(Board(24, [3], rollId: 1));
        animator.SetTarget(Board(21, [6, 2], rollId: 2, byHuman: false));

        animator.Advance(MotionPacing.FlightMs(byHuman: true));

        Assert.Equal(DieThrow.Opponent, animator.DiceThrow!.Value.Side);
    }

    [Fact]
    public void Ход_ИИ_во_время_отложенного_броска_летит_после_кубиков()
    {
        var animator = Started(TwoCheckers(24, 13, [3], rollId: 1, byHuman: true));
        animator.SetTarget(TwoCheckers(21, 13, [6, 2], rollId: 2, byHuman: false));
        var target = TwoCheckers(21, 5, [], rollId: 2, byHuman: false);
        animator.SetTarget(target);

        animator.Advance(MotionPacing.FlightMs(byHuman: true));
        animator.Advance(OpponentLandingMs + MotionPacing.FlightMs(byHuman: false));

        Assert.Same(target, animator.Display);
    }

    [Fact]
    public void Сброс_при_отложенном_броске_показывает_последний_снимок()
    {
        var animator = Started(Board(24, [3], rollId: 1));
        var target = Board(21, [6, 2], rollId: 2, byHuman: false);
        animator.SetTarget(target);

        animator.Settle();

        Assert.Same(target, animator.Display);
    }

    [Fact]
    public void Снимок_с_другим_броском_отменяет_отложенный()
    {
        var animator = Started(Board(24, [3], rollId: 1));
        animator.SetTarget(Board(21, [6, 2], rollId: 2, byHuman: false));
        var reset = Board(24, [], rollId: 3);
        animator.SetTarget(reset);

        animator.Advance(MotionPacing.FlightMs(byHuman: true) * 4);

        Assert.Same(reset, animator.Display);
    }

    [Fact]
    public void Выбор_шашки_во_время_полёта_сбитой_шашки_не_повторяет_удар()
    {
        var animator = Started(HitPosition(afterHit: false));
        var hit = HitPosition(afterHit: true);
        animator.SetTarget(hit);
        animator.Advance(MotionPacing.FlightMs(byHuman: true));
        animator.Advance(MotionPacing.FlightMs(byHuman: true) / 2);
        var beforeProgress = animator.Flight!.Progress;

        animator.SetTarget(hit with { SelectedPoint = 17 });

        Assert.NotNull(animator.Flight);
        Assert.False(animator.Flight!.IsWhite);
        Assert.Equal(FlightEndpoint.Bar, animator.Flight.To);
        Assert.InRange(animator.Flight.Progress, beforeProgress - 0.01f, beforeProgress + 0.01f);
    }

    [Fact]
    public void Следующий_ход_дубля_во_время_полёта_на_бар_не_повторяет_первый_удар()
    {
        var animator = Started(HitPosition(afterHit: false));
        animator.SetTarget(HitPosition(afterHit: true));
        animator.Advance(MotionPacing.FlightMs(byHuman: true));
        var next = HitPosition(afterHit: true, whitePoint: 15, dice: [2, 2, 2]);

        animator.SetTarget(next);

        Assert.NotNull(animator.Flight);
        Assert.False(animator.Flight!.IsWhite);
        Assert.Equal(FlightEndpoint.Bar, animator.Flight.To);
        animator.Advance(MotionPacing.FlightMs(byHuman: true) * 2);
        Assert.Same(next, animator.Display);
    }

    [Fact]
    public void Новый_бросок_во_время_полёта_на_бар_не_повторяет_удар_и_катит_кубики_после_посадки()
    {
        var animator = Started(HitPosition(afterHit: false));
        animator.SetTarget(HitPosition(afterHit: true));
        animator.Advance(MotionPacing.FlightMs(byHuman: true));
        var nextRoll = HitPosition(afterHit: true, dice: [6, 2]) with { RollId = 2, RollByHuman = false };

        animator.SetTarget(nextRoll);

        Assert.False(animator.Flight!.IsWhite);
        Assert.Equal(FlightEndpoint.Bar, animator.Flight.To);
        Assert.Null(animator.DiceThrow);
        animator.Advance(MotionPacing.FlightMs(byHuman: true));
        Assert.Equal(DieThrow.Opponent, animator.DiceThrow!.Value.Side);
        animator.Advance(DiceRollAnimation.ThrowDurationMs(DieThrow.Opponent) + MotionPacing.PauseAfterDiceMs(byHuman: false));
        Assert.Same(nextRoll, animator.Display);
    }

    [Fact]
    public void Во_время_броска_кубиков_кольца_доступных_шашек_скрыты()
    {
        var animator = Started(Board(24, [], rollId: 0));
        var target = WithHighlights(Board(24, [3, 5], rollId: 1), 24);

        animator.SetTarget(target);

        Assert.NotNull(animator.DiceThrow);
        Assert.Empty(animator.Display.MovablePoints);
        Assert.False(animator.Display.BarMovable);
    }

    [Fact]
    public void Во_время_броска_кубиков_выбор_и_цели_скрыты()
    {
        var animator = Started(Board(24, [], rollId: 0));
        var target = WithHighlights(Board(24, [3, 5], rollId: 1), 24);

        animator.SetTarget(target);

        Assert.Null(animator.Display.SelectedPoint);
        Assert.False(animator.Display.BarSelected);
        Assert.Empty(animator.Display.TargetPoints);
        Assert.False(animator.Display.HomeIsTarget);
    }

    [Fact]
    public void После_броска_новых_кубиков_подсветка_появляется()
    {
        var animator = Started(Board(24, [], rollId: 0));
        var target = WithHighlights(Board(24, [3, 5], rollId: 1), 24);
        animator.SetTarget(target);

        animator.Advance(DiceRollAnimation.ThrowDurationMs(DieThrow.Human));

        Assert.Same(target, animator.Display);
    }

    [Fact]
    public void Во_время_полёта_шашек_подсветка_следующего_хода_скрыта()
    {
        var animator = Started(Board(24, [3, 5], rollId: 1, byHuman: false));
        var target = WithHighlights(Board(21, [3, 5], rollId: 1, byHuman: false), 21);

        animator.SetTarget(target);

        Assert.NotNull(animator.Flight);
        Assert.Empty(animator.Display.MovablePoints);
    }

    [Fact]
    public void После_полёта_шашек_подсветка_следующего_хода_появляется()
    {
        var animator = Started(Board(24, [3, 5], rollId: 1, byHuman: false));
        var target = WithHighlights(Board(21, [3, 5], rollId: 1, byHuman: false), 21);
        animator.SetTarget(target);

        animator.Advance(MotionPacing.FlightMs(byHuman: false));

        Assert.Same(target, animator.Display);
    }

    [Fact]
    public void Во_время_броска_кубиков_человека_после_хода_соперника_подсветка_скрыта()
    {
        var animator = Started(Board(24, [3], rollId: 1, byHuman: false));
        var target = WithHighlights(Board(21, [6, 2], rollId: 2, byHuman: true), 21);
        animator.SetTarget(target);

        animator.Advance(MotionPacing.FlightMs(byHuman: false));

        Assert.NotNull(animator.DiceThrow);
        Assert.Empty(animator.Display.MovablePoints);
    }

    [Fact]
    public void После_броска_кубиков_человека_после_хода_соперника_подсветка_появляется()
    {
        var animator = Started(Board(24, [3], rollId: 1, byHuman: false));
        var target = WithHighlights(Board(21, [6, 2], rollId: 2, byHuman: true), 21);
        animator.SetTarget(target);
        animator.Advance(MotionPacing.FlightMs(byHuman: false));

        animator.Advance(DiceRollAnimation.ThrowDurationMs(DieThrow.Human));

        Assert.Same(target, animator.Display);
    }

    [Fact]
    public void Во_время_полёта_шашек_стрелки_и_маркеры_прошлого_хода_скрыты()
    {
        var animator = Started(Board(24, [3, 5], rollId: 1, byHuman: false));
        var target = WithHighlights(Board(21, [3, 5], rollId: 1, byHuman: false), 21) with
        {
            OpponentArrows = new[] { new HintArrow(24, 21) },
            LastMovePoints = new[] { 24, 21 },
        };

        animator.SetTarget(target);

        Assert.NotNull(animator.Flight);
        Assert.Empty(animator.Display.OpponentArrows);
        Assert.Empty(animator.Display.LastMovePoints);
    }

    [Fact]
    public void После_полёта_шашек_стрелки_и_маркеры_прошлого_хода_возвращаются()
    {
        var animator = Started(Board(24, [3, 5], rollId: 1, byHuman: false));
        var target = WithHighlights(Board(21, [3, 5], rollId: 1, byHuman: false), 21) with
        {
            OpponentArrows = new[] { new HintArrow(24, 21) },
            LastMovePoints = new[] { 24, 21 },
        };
        animator.SetTarget(target);

        animator.Advance(MotionPacing.FlightMs(byHuman: false));

        Assert.Same(target, animator.Display);
    }

    [Fact]
    public void Во_время_броска_кубиков_стрелки_намерения_скрыты()
    {
        var animator = Started(Board(24, [], rollId: 0));
        var rolled = Board(24, [3, 5], rollId: 1, byHuman: false);
        animator.SetTarget(rolled);
        animator.SetTarget(rolled with { PlannedArrows = new[] { new HintArrow(24, 21) } });
        animator.SetTarget(Board(21, [], rollId: 1, byHuman: false));

        animator.Advance(HalfThrowMs);

        Assert.Empty(animator.Display.PlannedArrows);
    }

    [Fact]
    public void После_посадки_кубиков_видны_стрелки_намерения_и_полёта_ещё_нет()
    {
        var animator = Started(Board(24, [], rollId: 0));
        var rolled = Board(24, [3, 5], rollId: 1, byHuman: false);
        animator.SetTarget(rolled);
        animator.SetTarget(rolled with { PlannedArrows = new[] { new HintArrow(24, 21) } });
        animator.SetTarget(Board(21, [], rollId: 1, byHuman: false));

        animator.Advance(DiceRollAnimation.ThrowDurationMs(DieThrow.Opponent));

        Assert.NotEmpty(animator.Display.PlannedArrows);
        Assert.Null(animator.Flight);
    }

    [Fact]
    public void С_началом_полёта_стрелки_намерения_скрываются()
    {
        var animator = Started(Board(24, [], rollId: 0));
        var rolled = Board(24, [3, 5], rollId: 1, byHuman: false);
        animator.SetTarget(rolled);
        animator.SetTarget(rolled with { PlannedArrows = new[] { new HintArrow(24, 21) } });
        animator.SetTarget(Board(21, [], rollId: 1, byHuman: false));
        animator.Advance(DiceRollAnimation.ThrowDurationMs(DieThrow.Opponent));

        animator.Advance(MotionPacing.IntentPauseMs(byHuman: false) - 1);
        Assert.NotEmpty(animator.Display.PlannedArrows);
        Assert.Null(animator.Flight);

        animator.Advance(1);
        Assert.NotNull(animator.Flight);
        Assert.Empty(animator.Display.PlannedArrows);
    }

    [Fact]
    public void Стрелки_намерения_появляются_если_план_пришёл_после_посадки_кубиков()
    {
        var animator = Started(Board(24, [], rollId: 0));
        var rolled = Board(24, [3, 5], rollId: 1, byHuman: false);
        animator.SetTarget(rolled);
        animator.Advance(DiceRollAnimation.ThrowDurationMs(DieThrow.Opponent));
        animator.SetTarget(rolled with { PlannedArrows = new[] { new HintArrow(24, 21) } });
        animator.SetTarget(Board(21, [], rollId: 1, byHuman: false));

        Assert.True(animator.IsActive);
        Assert.NotEmpty(animator.Display.PlannedArrows);
        Assert.Null(animator.Flight);

        animator.Advance(MotionPacing.IntentPauseMs(byHuman: false));

        Assert.NotNull(animator.Flight);
        Assert.Empty(animator.Display.PlannedArrows);
    }

    [Fact]
    public void После_хода_со_стрелками_намерения_остаются_только_стрелки_последнего_хода()
    {
        var animator = Started(Board(24, [], rollId: 0));
        var rolled = Board(24, [3, 5], rollId: 1, byHuman: false);
        animator.SetTarget(rolled);
        animator.SetTarget(rolled with { PlannedArrows = new[] { new HintArrow(24, 21) } });
        var target = Board(21, [], rollId: 1, byHuman: false) with
        {
            OpponentArrows = new[] { new HintArrow(24, 21) },
        };
        animator.SetTarget(target);
        animator.Advance(DiceRollAnimation.ThrowDurationMs(DieThrow.Opponent) + MotionPacing.IntentPauseMs(byHuman: false));

        animator.Advance(MotionPacing.FlightMs(byHuman: false));

        Assert.Same(target, animator.Display);
        Assert.Empty(animator.Display.PlannedArrows);
        Assert.NotEmpty(animator.Display.OpponentArrows);
    }
}
