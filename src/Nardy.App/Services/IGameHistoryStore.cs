namespace Nardy.App.Services;

/// <summary>Хранилище истории сыгранных партий.</summary>
public interface IGameHistoryStore
{
    /// <summary>Читает историю (от старых к новым); при отсутствии или порче файла — пустая история.</summary>
    /// <returns>Записи.</returns>
    IReadOnlyList<GameRecord> Load();

    /// <summary>Добавляет партию с учётом <see cref="GameHistory.MaxRecords"/>.</summary>
    /// <param name="record">Партия.</param>
    /// <returns>Успех или причина неудачи.</returns>
    Result Append(GameRecord record);
}
