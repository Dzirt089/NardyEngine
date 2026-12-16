namespace Nardy.Core;

/// <summary>Генератор легальных ходов коротких нард: шаги берутся из <see cref="IRules"/>.</summary>
public sealed class ShortMoveGenerator : StepSearchMoveGenerator
{
    private readonly IRules _rules;

    /// <summary>Создаёт генератор поверх правил.</summary>
    /// <param name="rules">Правила, определяющие одиночные шаги.</param>
    public ShortMoveGenerator(IRules rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        _rules = rules;
    }

    /// <inheritdoc />
    protected override IReadOnlyList<Move> GetSteps(Board board, PlayerColor player, int die, IReadOnlyList<int> remainingDice) =>
        _rules.GetStepMoves(board, player, die);
}
