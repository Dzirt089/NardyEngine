namespace Nardy.AI;

/// <summary>Выбирает равновероятно любой легальный шаг; уровень 30 кю.</summary>
public sealed class RandomMoveSelector : IMoveSelector
{
    private readonly IRules _rules;
    private readonly Random _random;

    /// <summary>Создаёт селектор.</summary>
    /// <param name="rules">Правила варианта.</param>
    /// <param name="random">Источник случайности (с фиксированным seed — детерминированный выбор).</param>
    public RandomMoveSelector(IRules rules, Random random)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(random);
        _rules = rules;
        _random = random;
    }

    /// <inheritdoc />
    public Move SelectMove(Board board, IReadOnlyList<int> remainingDice, PlayerColor player)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(remainingDice);
        ArgumentNullException.ThrowIfNull(player);

        var moves = _rules.MoveGenerator.GenerateLegalMoves(board, player, remainingDice);
        return moves.Count == 0 ? Move.Pass() : moves[_random.Next(moves.Count)];
    }
}
