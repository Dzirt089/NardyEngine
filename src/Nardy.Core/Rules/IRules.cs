namespace Nardy.Core;

/// <summary>
/// Правила варианта нард (D-001). Вся логика, зависящая от варианта, живёт в реализациях, а не в <c>if (variant == ...)</c>.
/// </summary>
public interface IRules
{
    /// <summary>Вариант нард, который реализует этот набор правил.</summary>
    NardyVariant Variant { get; }

    /// <summary>Генератор легальных ходов, согласованный с этими правилами.</summary>
    IMoveGenerator MoveGenerator { get; }

    /// <summary>Создаёт стартовую расстановку.</summary>
    /// <returns>Новая доска.</returns>
    Board CreateInitialBoard();

    /// <summary>
    /// Все допустимые одиночные шаги на значение одного кубика. Не учитывает требование «играть максимум кубиков»
    /// — оно относится к броску целиком и проверяется генератором.
    /// </summary>
    /// <param name="board">Позиция.</param>
    /// <param name="player">Игрок.</param>
    /// <param name="die">Значение кубика, 1..6.</param>
    /// <returns>Неизменяемый список ходов.</returns>
    IReadOnlyList<Move> GetStepMoves(Board board, PlayerColor player, int die);

    /// <summary>Проверяет одиночный шаг и объясняет отказ.</summary>
    /// <param name="board">Позиция.</param>
    /// <param name="player">Игрок.</param>
    /// <param name="move">Проверяемый ход.</param>
    /// <returns>Успех или причина отказа на русском языке; исключений не бросает.</returns>
    Result<Unit> ValidateStep(Board board, PlayerColor player, Move move);

    /// <summary>Выиграл ли игрок в данной позиции.</summary>
    /// <param name="board">Позиция.</param>
    /// <param name="player">Игрок.</param>
    /// <returns><see langword="true"/>, если игрок выбросил все шашки.</returns>
    bool HasWon(Board board, PlayerColor player);
}
