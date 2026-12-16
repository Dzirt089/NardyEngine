namespace Nardy.AI;

/// <summary>
/// Монте-Карло выбор шага для длинных нард: playout-ы идут по переданным правилам длинных нард, обрезанные
/// playout-ы оценивает <see cref="LongHeuristicEvaluator"/>. Бюджет — число playout-ов, а не время (backend.md §7).
/// </summary>
public sealed class LongMctsMoveSelector : IMoveSelector
{
    private readonly MctsMoveSelector _inner;

    /// <summary>Создаёт селектор.</summary>
    /// <param name="rules">Правила длинных нард (<see cref="LongRules"/>).</param>
    /// <param name="random">Источник случайности: при фиксированном seed выбор детерминирован.</param>
    /// <param name="playoutBudget">Число playout-ов на выбор шага; должно быть положительным.</param>
    public LongMctsMoveSelector(IRules rules, Random random, int playoutBudget)
    {
        ArgumentNullException.ThrowIfNull(rules);
        _inner = new MctsMoveSelector(rules, random, playoutBudget, new LongHeuristicEvaluator());
    }

    /// <inheritdoc />
    public Move SelectMove(Board board, IReadOnlyList<int> remainingDice, PlayerColor player) =>
        _inner.SelectMove(board, remainingDice, player);
}
