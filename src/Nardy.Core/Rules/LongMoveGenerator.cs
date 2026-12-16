namespace Nardy.Core;

/// <summary>
/// Генератор легальных ходов длинных нард. Отличается от короткого только источником шагов: на первом броске
/// дубля 3-3, 4-4, 6-6 шаги с головы помечаются как открывающие второй шаг с головы.
/// </summary>
public sealed class LongMoveGenerator : StepSearchMoveGenerator
{
    private readonly LongRules _rules;

    /// <summary>Создаёт генератор поверх правил длинных нард.</summary>
    /// <param name="rules">Правила, определяющие одиночные шаги.</param>
    public LongMoveGenerator(LongRules rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        _rules = rules;
    }

    /// <inheritdoc />
    protected override IReadOnlyList<Move> GetSteps(Board board, PlayerColor player, int die, IReadOnlyList<int> remainingDice)
    {
        var steps = _rules.GetStepMoves(board, player, die);
        if (!_rules.OpensExtraHeadStep(board, player, die, remainingDice))
        {
            return steps;
        }

        return steps
            .Select(step => step.IsHeadStep ? step.AsHeadStep(true) : step)
            .ToList()
            .AsReadOnly();
    }
}
