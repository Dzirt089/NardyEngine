using Nardy.App.Services;

namespace Nardy.App.Tests.Support;

/// <summary>Каждый раз отдаёт генератор с одним и тем же seed: первый бросок равен <c>Dice.Roll(new Random(seed))</c>.</summary>
internal sealed class FixedRandomFactory : IRandomFactory
{
    private readonly int _seed;

    public FixedRandomFactory(int seed)
    {
        _seed = seed;
    }

    public Random Create() => new(_seed);
}
