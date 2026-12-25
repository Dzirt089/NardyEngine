namespace Nardy.App.Controls;

/// <summary>
/// Темп анимаций доски (спека 16, §2): длительность полёта шашки, паузы хода соперника, плавность и дуга подъёма.
/// Ход соперника нарочно медленнее, чтобы было видно, как он ходит; «Уменьшить анимации» отключает всё это в <see cref="BoardAnimator"/>.
/// </summary>
public static class MotionPacing
{
    /// <summary>Полёт шашки человека, мс.</summary>
    public const int HumanFlightMs = 380;

    /// <summary>Полёт шашки соперника, мс.</summary>
    public const int OpponentFlightMs = 650;

    /// <summary>Пауза после посадки кубиков соперника до первого полёта, мс.</summary>
    public const int OpponentPauseAfterDiceMs = 450;

    /// <summary>Пауза между шагами хода соперника, мс.</summary>
    public const int OpponentPauseBetweenStepsMs = 280;

    /// <summary>Пауза намерения: показ стрелок запланированного хода соперника до первого полёта, мс.</summary>
    public const int OpponentIntentPauseMs = 900;

    private const float Half = 0.5f;
    private const float EaseCubeScale = 4f;
    private const float EaseTailScale = 2f;

    /// <summary>Длительность полёта одной шашки.</summary>
    /// <param name="byHuman">Ходит человек.</param>
    /// <returns>Миллисекунды.</returns>
    public static int FlightMs(bool byHuman) => byHuman ? HumanFlightMs : OpponentFlightMs;

    /// <summary>Пауза после посадки кубиков до первого полёта.</summary>
    /// <param name="byHuman">Ходит человек.</param>
    /// <returns>Миллисекунды; у человека 0.</returns>
    public static int PauseAfterDiceMs(bool byHuman) => byHuman ? 0 : OpponentPauseAfterDiceMs;

    /// <summary>Пауза между шагами одного хода.</summary>
    /// <param name="byHuman">Ходит человек.</param>
    /// <returns>Миллисекунды; у человека 0.</returns>
    public static int PauseBetweenStepsMs(bool byHuman) => byHuman ? 0 : OpponentPauseBetweenStepsMs;

    /// <summary>Пауза показа стрелок запланированного хода до первого полёта.</summary>
    /// <param name="byHuman">Ходит человек.</param>
    /// <returns>Миллисекунды; у человека 0.</returns>
    public static int IntentPauseMs(bool byHuman) => byHuman ? 0 : OpponentIntentPauseMs;

    /// <summary>Полёт шашки с учётом скорости анимаций.</summary>
    /// <param name="byHuman">Ходит человек.</param>
    /// <param name="speed">Скорость.</param>
    /// <returns>Миллисекунды.</returns>
    public static int FlightMs(bool byHuman, Nardy.App.Services.AnimationSpeed speed) => Scaled(FlightMs(byHuman), speed);

    /// <summary>Пауза после броска соперника с учётом скорости.</summary>
    /// <param name="byHuman">Ходит человек.</param>
    /// <param name="speed">Скорость.</param>
    /// <returns>Миллисекунды.</returns>
    public static int PauseAfterDiceMs(bool byHuman, Nardy.App.Services.AnimationSpeed speed) => Scaled(PauseAfterDiceMs(byHuman), speed);

    /// <summary>Пауза между шагами соперника с учётом скорости.</summary>
    /// <param name="byHuman">Ходит человек.</param>
    /// <param name="speed">Скорость.</param>
    /// <returns>Миллисекунды.</returns>
    public static int PauseBetweenStepsMs(bool byHuman, Nardy.App.Services.AnimationSpeed speed) => Scaled(PauseBetweenStepsMs(byHuman), speed);

    /// <summary>Пауза намерения с учётом скорости.</summary>
    /// <param name="byHuman">Ходит человек.</param>
    /// <param name="speed">Скорость.</param>
    /// <returns>Миллисекунды.</returns>
    public static int IntentPauseMs(bool byHuman, Nardy.App.Services.AnimationSpeed speed) => Scaled(IntentPauseMs(byHuman), speed);

    private static int Scaled(int milliseconds, Nardy.App.Services.AnimationSpeed speed)
    {
        ArgumentNullException.ThrowIfNull(speed);
        return speed.Scale(milliseconds);
    }

    /// <summary>Плавность «разгон—торможение» (кубическая): 0→0, 0.5→0.5, 1→1, монотонно.</summary>
    /// <param name="time">Доля времени полёта; вне 0..1 обрезается.</param>
    /// <returns>Доля пути 0..1.</returns>
    public static float Ease(float time)
    {
        var t = Math.Clamp(time, 0f, 1f);
        if (t < Half)
        {
            return EaseCubeScale * t * t * t;
        }

        var tail = (-EaseTailScale * t) + EaseTailScale;
        return 1f - (tail * tail * tail / EaseTailScale);
    }

    /// <summary>Дуга подъёма шашки: 0 у краёв полёта, 1 в середине.</summary>
    /// <param name="time">Доля времени полёта; вне 0..1 даёт 0.</param>
    /// <returns>Высота подъёма 0..1.</returns>
    public static float Arc(float time) => time is <= 0f or >= 1f ? 0f : MathF.Sin(MathF.PI * time);
}
