namespace Nardy.App.Services;

/// <summary>Правила истории партий: предел длины и подсчёт итогов по уровню.</summary>
public static class GameHistory
{
    /// <summary>Сколько последних партий хранится; старые вытесняются, файл не растёт бесконечно.</summary>
    public const int MaxRecords = 500;

    /// <summary>Добавляет запись в конец и отбрасывает самые старые сверх <see cref="MaxRecords"/>.</summary>
    /// <param name="records">Прежняя история (от старых к новым).</param>
    /// <param name="record">Новая партия.</param>
    /// <returns>Новая история.</returns>
    public static IReadOnlyList<GameRecord> Append(IReadOnlyList<GameRecord> records, GameRecord record)
    {
        ArgumentNullException.ThrowIfNull(records);
        ArgumentNullException.ThrowIfNull(record);
        var all = records.Append(record).ToList();
        return all.Skip(Math.Max(0, all.Count - MaxRecords)).ToList().AsReadOnly();
    }

    /// <summary>Считает победы и партии против уровня в варианте.</summary>
    /// <param name="records">История.</param>
    /// <param name="variant">Имя варианта.</param>
    /// <param name="level">Имя уровня.</param>
    /// <returns>Итог.</returns>
    public static LevelTally TallyFor(IReadOnlyList<GameRecord> records, string variant, string level)
    {
        ArgumentNullException.ThrowIfNull(records);
        var games = records.Where(record => record.Variant == variant && record.Level == level).ToList();
        return new LevelTally(games.Count(record => record.Won), games.Count);
    }
}
