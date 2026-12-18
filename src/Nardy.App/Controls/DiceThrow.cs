namespace Nardy.App.Controls;

/// <summary>Кто бросает кубики: от этого зависит, с какой стороны доски они влетают.</summary>
public enum DieThrow
{
    /// <summary>Человек: кубики влетают снизу, со стороны игрока.</summary>
    Human,

    /// <summary>Соперник: кубики влетают сверху и чуть быстрее.</summary>
    Opponent,
}

/// <summary>
/// Положение одного кубика в кадре броска. Смещения и подскок — в долях стороны кубика относительно его места покоя
/// (<see cref="BoardLayout.DieRect"/>), чтобы кадр не зависел от размера доски.
/// </summary>
/// <param name="OffsetX">Смещение по горизонтали.</param>
/// <param name="OffsetY">Смещение по вертикали (больше нуля — ниже места покоя).</param>
/// <param name="Lift">Высота подскока над сукном (не меньше нуля).</param>
/// <param name="RotationDeg">Поворот в плоскости доски, градусы.</param>
/// <param name="Face">Видимая верхняя грань, от 1 до 6.</param>
/// <param name="Tumble">Сила кувырка от 0 до 1: насколько видны боковые грани.</param>
/// <param name="Settled">Кубик лёг и больше не движется.</param>
public readonly record struct DieFrame(float OffsetX, float OffsetY, float Lift, float RotationDeg, int Face, float Tumble, bool Settled)
{
    /// <summary>Кадр покоя: кубик на своём месте, сверху — значение броска.</summary>
    /// <param name="face">Значение броска.</param>
    /// <returns>Кадр покоя.</returns>
    public static DieFrame Rest(int face) => new(0f, 0f, 0f, 0f, face, 0f, true);
}

/// <summary>Идущий бросок: кто бросает и сколько миллисекунд прошло.</summary>
/// <param name="Side">Кто бросает.</param>
/// <param name="ElapsedMs">Прошедшее время броска.</param>
public readonly record struct DiceThrowState(DieThrow Side, int ElapsedMs);

/// <summary>Объёмный бросок: кадр — чистая функция времени и итогового значения, значения кубиков приходят из логики.</summary>
public static partial class DiceRollAnimation
{
    /// <summary>Длительность броска человека, мс.</summary>
    public const int HumanThrowMs = 1150;

    /// <summary>Длительность броска соперника, мс: чуть короче, чтобы ход ИИ не затягивался.</summary>
    public const int OpponentThrowMs = 1050;

    // Кубики дубля стартуют с небольшим сдвигом: так четыре кубика не летят строем.
    private const int StaggerMs = 40;

    // Доля времени на подлёт к месту; остаток — затухающие отскоки на месте.
    private const float TravelShare = 0.78f;

    // После этой доли сверху видна итоговая грань: игрок успевает её прочитать до посадки.
    private const float FaceSettleShare = 0.72f;

    private const float StartDistance = 3.2f;
    private const float LateralSpread = 0.7f;
    private const float LateralStep = 0.35f;
    private const float MaxLift = 0.9f;
    private const float Bounces = 2f;
    private const float SpinTurns = 1.25f;
    private const float FullTurnDeg = 360f;
    private const float TumbleCycles = 4f;
    private const int PairSize = 2;

    /// <summary>Длительность броска.</summary>
    /// <param name="side">Кто бросает.</param>
    /// <param name="reduceMotion">Анимации уменьшены: бросок показывается сразу.</param>
    /// <returns>Длительность, мс.</returns>
    public static int ThrowDurationMs(DieThrow side, bool reduceMotion = false) =>
        reduceMotion ? 0 : side == DieThrow.Human ? HumanThrowMs : OpponentThrowMs;

    /// <summary>
    /// Нужно ли запускать бросок. Новый бросок узнаётся по номеру, а не по значениям: иначе повтор тех же чисел
    /// соперником остался бы без анимации.
    /// </summary>
    /// <param name="previousRollId">Номер броска на экране.</param>
    /// <param name="rollId">Номер броска в новом снимке.</param>
    /// <param name="diceCount">Сколько кубиков в новом снимке.</param>
    /// <returns><see langword="true"/>, если бросок новый и кубики есть.</returns>
    public static bool ShouldStart(long previousRollId, long rollId, int diceCount) => diceCount > 0 && rollId != previousRollId;

    /// <summary>Кадр одного кубика.</summary>
    /// <param name="dieIndex">Номер кубика.</param>
    /// <param name="dieCount">Сколько кубиков в броске (2 или 4 при дубле).</param>
    /// <param name="side">Кто бросает.</param>
    /// <param name="elapsedMs">Время от начала броска, мс; отрицательное считается нулём.</param>
    /// <param name="finalValue">Значение кубика из логики.</param>
    /// <returns>Кадр; после окончания броска — <see cref="DieFrame.Rest"/>.</returns>
    public static DieFrame Frame(int dieIndex, int dieCount, DieThrow side, int elapsedMs, int finalValue)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(dieIndex);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(dieCount, dieIndex);
        ArgumentOutOfRangeException.ThrowIfLessThan(finalValue, MinFace);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(finalValue, MaxFace);

        var elapsed = Math.Max(0, elapsedMs);
        var ownDuration = ThrowDurationMs(side) - (StaggerMs * (dieCount - 1));
        var local = elapsed - (dieIndex * StaggerMs);
        var progress = Math.Clamp((float)local / ownDuration, 0f, 1f);
        if (progress >= 1f)
        {
            return DieFrame.Rest(finalValue);
        }

        var travel = Math.Min(1f, progress / TravelShare);
        var remaining = 1f - EaseOutCubic(travel);
        var direction = side == DieThrow.Human ? 1f : -1f;
        var sign = dieIndex % PairSize == 0 ? -1f : 1f;
        var lateral = sign * LateralSpread * (1f + ((dieIndex / PairSize) * LateralStep)) * remaining;
        var decay = (1f - progress) * (1f - progress);
        var lift = MathF.Abs(MathF.Sin(progress * MathF.PI * Bounces)) * MaxLift * decay;
        var rotation = -sign * SpinTurns * FullTurnDeg * remaining;
        var tumble = MathF.Abs(MathF.Sin(progress * MathF.PI * TumbleCycles)) * (1f - progress);
        var face = progress >= FaceSettleShare ? finalValue : Face(dieIndex, elapsed / FrameMs);
        return new DieFrame(lateral, direction * StartDistance * remaining, lift, rotation, face, tumble, false);
    }

    private static float EaseOutCubic(float t)
    {
        var inverse = 1f - t;
        return 1f - (inverse * inverse * inverse);
    }
}
