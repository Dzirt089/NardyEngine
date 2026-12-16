namespace Nardy.AI;

/// <summary>Слабые уровни (25 и 20 кю): с заданной вероятностью играет случайный шаг, иначе — эвристический.</summary>
public sealed class MixedMoveSelector : IMoveSelector
{
    private readonly IMoveSelector _randomSelector;
    private readonly IMoveSelector _strongSelector;
    private readonly int _randomnessPercent;
    private readonly Random _random;

    /// <summary>Создаёт селектор.</summary>
    /// <param name="randomSelector">Селектор случайных шагов.</param>
    /// <param name="strongSelector">Селектор «осмысленных» шагов.</param>
    /// <param name="randomnessPercent">Доля случайных шагов, 0..100.</param>
    /// <param name="random">Источник случайности для решения «случайный или осмысленный».</param>
    public MixedMoveSelector(IMoveSelector randomSelector, IMoveSelector strongSelector, int randomnessPercent, Random random)
    {
        ArgumentNullException.ThrowIfNull(randomSelector);
        ArgumentNullException.ThrowIfNull(strongSelector);
        ArgumentNullException.ThrowIfNull(random);
        ArgumentOutOfRangeException.ThrowIfNegative(randomnessPercent);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(randomnessPercent, DifficultyLevel.MaxRandomnessPercent);
        _randomSelector = randomSelector;
        _strongSelector = strongSelector;
        _randomnessPercent = randomnessPercent;
        _random = random;
    }

    /// <inheritdoc />
    public Move SelectMove(Board board, IReadOnlyList<int> remainingDice, PlayerColor player)
    {
        var chosen = _random.Next(DifficultyLevel.MaxRandomnessPercent) < _randomnessPercent ? _randomSelector : _strongSelector;
        return chosen.SelectMove(board, remainingDice, player);
    }
}
