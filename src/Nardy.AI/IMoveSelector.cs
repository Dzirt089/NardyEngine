namespace Nardy.AI;

/// <summary>
/// Выбор хода. Ход в нардах состоит из 2–4 шагов, поэтому селектор выбирает один следующий шаг при заданных
/// оставшихся кубиках; вызывающий повторяет вызов, пока кубики не закончатся.
/// </summary>
public interface IMoveSelector
{
    /// <summary>Выбирает следующий шаг при ещё не использованных кубиках.</summary>
    /// <param name="board">Позиция.</param>
    /// <param name="remainingDice">Оставшиеся значения кубиков (для дубля — до четырёх).</param>
    /// <param name="player">Ходящий игрок.</param>
    /// <returns>Легальный шаг или <see cref="Move.Pass"/>, если ходить нечем.</returns>
    Move SelectMove(Board board, IReadOnlyList<int> remainingDice, PlayerColor player);

    /// <summary>Выбирает первый шаг только что брошенных кубиков.</summary>
    /// <param name="board">Позиция.</param>
    /// <param name="dice">Выпавший бросок.</param>
    /// <param name="player">Ходящий игрок.</param>
    /// <returns>Легальный шаг или <see cref="Move.Pass"/>, если ходить нечем.</returns>
    Move SelectMove(Board board, Dice dice, PlayerColor player) => SelectMove(board, dice.Values(), player);

    /// <summary>Выбирает следующий шаг с возможностью досрочно отменить поиск.</summary>
    /// <param name="board">Позиция.</param>
    /// <param name="remainingDice">Оставшиеся значения кубиков (для дубля — до четырёх).</param>
    /// <param name="player">Ходящий игрок.</param>
    /// <param name="cancellationToken">Токен отмены фонового расчёта.</param>
    /// <returns>Легальный шаг или <see cref="Move.Pass"/>, если ходить нечем.</returns>
    Move SelectMove(Board board, IReadOnlyList<int> remainingDice, PlayerColor player, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return SelectMove(board, remainingDice, player);
    }
}
