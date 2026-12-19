namespace Nardy.App.Services;

/// <summary>Скорость анимаций хода (спека 20): множитель длительности полётов и пауз.</summary>
public sealed class AnimationSpeed : Enumeration
{
    /// <summary>Медленно: в полтора раза дольше.</summary>
    public static readonly AnimationSpeed Slow = new(1, "Slow", 1.5);

    /// <summary>Обычно: прежний темп.</summary>
    public static readonly AnimationSpeed Normal = new(2, "Normal", 1.0);

    /// <summary>Быстро: примерно вдвое короче.</summary>
    public static readonly AnimationSpeed Fast = new(3, "Fast", 0.55);

    private AnimationSpeed(int id, string name, double durationScale)
        : base(id, name)
    {
        DurationScale = durationScale;
    }

    /// <summary>Множитель длительности.</summary>
    public double DurationScale { get; }

    /// <summary>Масштабирует длительность.</summary>
    /// <param name="milliseconds">Длительность при обычной скорости.</param>
    /// <returns>Длительность при этой скорости.</returns>
    public int Scale(int milliseconds) => (int)Math.Round(milliseconds * DurationScale);
}
