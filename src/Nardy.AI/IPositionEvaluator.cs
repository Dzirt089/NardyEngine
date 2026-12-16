namespace Nardy.AI;

/// <summary>Порт оценки позиции: эвристика сейчас, нейросеть (<c>Nardy.AI.Onnx</c>) позже.</summary>
public interface IPositionEvaluator
{
    /// <summary>
    /// Готов ли оценщик считать (например, загружена ли модель). Фабрика не выдаёт нейросетевой уровень
    /// с неготовым оценщиком.
    /// </summary>
    bool IsReady { get; }

    /// <summary>
    /// Оценивает позицию с точки зрения игрока; предполагается, что очередь хода у соперника
    /// (позиция после хода игрока).
    /// </summary>
    /// <param name="board">Позиция.</param>
    /// <param name="player">Игрок, для которого считается оценка.</param>
    /// <returns>Вероятность победы игрока в диапазоне от 0 до 1.</returns>
    float Evaluate(Board board, PlayerColor player);
}
