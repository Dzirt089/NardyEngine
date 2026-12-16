using Nardy.App.Services;

namespace Nardy.App.Desktop.Diagnostics;

/// <summary>Генераторы с фиксированным seed: проверочные режимы дают один и тот же результат.</summary>
internal sealed class FixedSeedRandomFactory : IRandomFactory
{
    private readonly int _seed;
    private int _created;

    /// <summary>Создаёт фабрику.</summary>
    /// <param name="seed">Начальный seed.</param>
    public FixedSeedRandomFactory(int seed)
    {
        _seed = seed;
    }

    /// <inheritdoc />
    public Random Create() => new(_seed + _created++);
}
