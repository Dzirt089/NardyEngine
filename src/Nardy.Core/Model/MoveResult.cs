namespace Nardy.Core;

/// <summary>
/// Итог попытки применить ход в <see cref="GameState"/>: либо успех с подробностями, либо отказ с причиной на русском.
/// </summary>
public readonly record struct MoveResult
{
    private MoveResult(bool isSuccess, Move move, string error, bool captured, bool turnCompleted)
    {
        IsSuccess = isSuccess;
        Move = move;
        Error = error;
        Captured = captured;
        TurnCompleted = turnCompleted;
    }

    /// <summary>Ход применён.</summary>
    public bool IsSuccess { get; }

    /// <summary>Применённый (или отвергнутый) ход.</summary>
    public Move Move { get; }

    /// <summary>Причина отказа; для успеха — пустая строка.</summary>
    public string Error { get; }

    /// <summary>Ход побил шашку соперника.</summary>
    public bool Captured { get; }

    /// <summary>Ход закончил очередь игрока (кубики исчерпаны, ходов нет или партия завершена).</summary>
    public bool TurnCompleted { get; }

    /// <summary>Успешный результат.</summary>
    /// <param name="move">Применённый ход.</param>
    /// <param name="captured">Был ли побит соперник.</param>
    /// <param name="turnCompleted">Закончилась ли очередь игрока.</param>
    /// <returns>Результат.</returns>
    public static MoveResult Success(Move move, bool captured, bool turnCompleted) =>
        new(true, move, string.Empty, captured, turnCompleted);

    /// <summary>Отказ.</summary>
    /// <param name="move">Отвергнутый ход.</param>
    /// <param name="error">Причина на русском языке.</param>
    /// <returns>Результат.</returns>
    public static MoveResult Failure(Move move, string error)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(error);
        return new MoveResult(false, move, error, false, false);
    }
}
