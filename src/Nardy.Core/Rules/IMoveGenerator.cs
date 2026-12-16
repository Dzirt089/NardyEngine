namespace Nardy.Core;

/// <summary>Генератор легальных ходов для выпавших кубиков.</summary>
public interface IMoveGenerator
{
    /// <summary>
    /// Все допустимые полные последовательности ходов для броска с учётом максимального использования кубиков.
    /// </summary>
    /// <param name="board">Позиция.</param>
    /// <param name="player">Игрок.</param>
    /// <param name="dice">Бросок.</param>
    /// <returns>Список последовательностей; пустой, если ходить нечем (тогда игрок пропускает ход).</returns>
    IReadOnlyList<IReadOnlyList<Move>> GenerateSequences(Board board, PlayerColor player, Dice dice);

    /// <summary>Допустимые следующие ходы при ещё не использованных кубиках.</summary>
    /// <param name="board">Позиция.</param>
    /// <param name="player">Игрок.</param>
    /// <param name="remainingDice">Оставшиеся значения кубиков (для дубля — до четырёх).</param>
    /// <returns>Список ходов без повторов; пустой, если ходить нечем.</returns>
    IReadOnlyList<Move> GenerateLegalMoves(Board board, PlayerColor player, IReadOnlyList<int> remainingDice);
}
