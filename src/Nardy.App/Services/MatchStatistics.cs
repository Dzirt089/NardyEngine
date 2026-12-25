using System.Globalization;

namespace Nardy.App.Services;

/// <summary>Строка столбчатой диаграммы: категория, победы и поражения.</summary>
/// <param name="Label">Название категории.</param>
/// <param name="Wins">Число побед.</param>
/// <param name="Losses">Число поражений.</param>
public sealed record StatsBarItem(string Label, int Wins, int Losses)
{
    /// <summary>Всего партий в категории.</summary>
    public int Games => Wins + Losses;

    /// <summary>Подпись значения для диаграммы.</summary>
    public string Summary => string.Create(CultureInfo.CurrentCulture, $"{Wins} / {Games}");
}

/// <summary>Исход последней партии для графика динамики.</summary>
/// <param name="Won">Победа человека (в партии с другом — Белых).</param>
/// <param name="Label">Подпись (режим или дата).</param>
public sealed record StatsOutcome(bool Won, string Label);

/// <summary>Точка графика накопительной доли побед.</summary>
/// <param name="GameNumber">Номер партии в окне графика, начиная с 1.</param>
/// <param name="WinRatePercent">Накопительная доля побед в процентах 0..100.</param>
public sealed record StatsTrendPoint(int GameNumber, double WinRatePercent);

/// <summary>Кубики одной партии для графика сравнения с соперником.</summary>
/// <param name="HumanPips">Сумма очков кубиков человека.</param>
/// <param name="OpponentPips">Сумма очков кубиков соперника.</param>
public sealed record StatsDicePoint(int HumanPips, int OpponentPips);

/// <summary>Сводка подробной статистики партий.</summary>
/// <param name="Games">Всего партий.</param>
/// <param name="Wins">Побед.</param>
/// <param name="Losses">Поражений.</param>
/// <param name="AiGames">Партий с ИИ.</param>
/// <param name="FriendGames">Партий с другом на одном устройстве.</param>
/// <param name="NetworkGames">Партий по Wi-Fi.</param>
/// <param name="TotalDurationSeconds">Суммарная длительность, секунды.</param>
/// <param name="TotalMoves">Суммарно шагов.</param>
/// <param name="TotalHints">Суммарно подсказок.</param>
/// <param name="ByMode">Итоги по режимам.</param>
/// <param name="ByLevel">Итоги против уровней ИИ.</param>
/// <param name="ByVariant">Итоги по вариантам нард.</param>
/// <param name="Recent">Последние исходы (от старых к новым).</param>
/// <param name="LastGame">Последняя записанная партия или <see langword="null"/>.</param>
/// <param name="RecentRecords">Последние партии (новые сверху) для списка на экране.</param>
/// <param name="WinRateTrend">Накопительная доля побед по последним партиям.</param>
/// <param name="DiceSeries">Сумма очков кубиков по последним партиям.</param>
/// <param name="AverageDurationSeconds">Средняя длительность партии, секунды.</param>
/// <param name="AverageMoves">Среднее число шагов на партию.</param>
/// <param name="AverageMistakes">Среднее число ошибок и неточностей на партию.</param>
/// <param name="AverageHints">Среднее число подсказок на партию.</param>
public sealed record MatchStats(
    int Games,
    int Wins,
    int Losses,
    int AiGames,
    int FriendGames,
    int NetworkGames,
    int TotalDurationSeconds,
    int TotalMoves,
    int TotalHints,
    IReadOnlyList<StatsBarItem> ByMode,
    IReadOnlyList<StatsBarItem> ByLevel,
    IReadOnlyList<StatsBarItem> ByVariant,
    IReadOnlyList<StatsOutcome> Recent,
    GameRecord? LastGame,
    IReadOnlyList<GameRecord> RecentRecords,
    IReadOnlyList<StatsTrendPoint> WinRateTrend,
    IReadOnlyList<StatsDicePoint> DiceSeries,
    double AverageDurationSeconds,
    double AverageMoves,
    double AverageMistakes,
    double AverageHints)
{
    /// <summary>Пустая статистика.</summary>
    public static MatchStats Empty { get; } = new(
        0,
        0,
        0,
        0,
        0,
        0,
        0,
        0,
        0,
        Array.Empty<StatsBarItem>(),
        Array.Empty<StatsBarItem>(),
        Array.Empty<StatsBarItem>(),
        Array.Empty<StatsOutcome>(),
        null,
        Array.Empty<GameRecord>(),
        Array.Empty<StatsTrendPoint>(),
        Array.Empty<StatsDicePoint>(),
        0,
        0,
        0,
        0);

    /// <summary>Доля побед от 0 до 1.</summary>
    public double WinRate => Games == 0 ? 0 : (double)Wins / Games;
}

/// <summary>Расчёт подробной статистики по истории партий (только чтение, без состояния).</summary>
public static class MatchStatistics
{
    /// <summary>Сколько последних исходов показывать на графике динамики.</summary>
    public const int RecentOutcomesShown = 12;

    /// <summary>Сколько последних партий показывать списком.</summary>
    public const int RecentRecordsShown = 5;

    /// <summary>Сколько последних партий показывать на графике накопительной доли побед.</summary>
    public const int TrendGamesShown = 20;

    /// <summary>Сколько последних партий показывать на графике кубиков.</summary>
    public const int DiceSeriesShown = 12;

    /// <summary>Считает сводку по истории.</summary>
    /// <param name="records">История от старых к новым.</param>
    /// <returns>Сводка; для пустой истории — <see cref="MatchStats.Empty"/>.</returns>
    public static MatchStats Summarize(IReadOnlyList<GameRecord> records)
    {
        ArgumentNullException.ThrowIfNull(records);
        if (records.Count == 0)
        {
            return MatchStats.Empty;
        }

        var wins = records.Count(record => record.Won);
        var losses = records.Count - wins;
        var aiGames = records.Count(record => ModeOf(record) == GameModes.Ai);
        var friendGames = records.Count(record => ModeOf(record) == GameModes.Friend);
        var networkGames = records.Count(record => ModeOf(record) == GameModes.Network);
        var recent = records
            .Skip(Math.Max(0, records.Count - RecentOutcomesShown))
            .Select(record => new StatsOutcome(record.Won, GameModes.Title(ModeOf(record))))
            .ToList()
            .AsReadOnly();
        var recentRecords = records
            .Reverse()
            .Take(RecentRecordsShown)
            .ToList()
            .AsReadOnly();
        var trendRecords = records.Skip(Math.Max(0, records.Count - TrendGamesShown)).ToList();
        var trend = new List<StatsTrendPoint>(trendRecords.Count);
        var cumulativeWins = 0;
        for (var index = 0; index < trendRecords.Count; index++)
        {
            if (trendRecords[index].Won)
            {
                cumulativeWins++;
            }

            trend.Add(new StatsTrendPoint(index + 1, 100.0 * cumulativeWins / (index + 1)));
        }

        var diceSeries = records
            .Skip(Math.Max(0, records.Count - DiceSeriesShown))
            .Select(record => new StatsDicePoint(record.HumanDicePips, record.OpponentDicePips))
            .ToList()
            .AsReadOnly();
        var totalMistakes = records.Sum(record => Math.Max(0, record.Mistakes) + Math.Max(0, record.Inaccuracies));
        var totalDuration = records.Sum(record => Math.Max(0, record.DurationSeconds));
        var totalMoves = records.Sum(record => Math.Max(0, record.Moves));
        var totalHints = records.Sum(record => Math.Max(0, record.HintsUsed));

        return new MatchStats(
            records.Count,
            wins,
            losses,
            aiGames,
            friendGames,
            networkGames,
            totalDuration,
            totalMoves,
            totalHints,
            BuildByMode(records),
            BuildByLevel(records),
            BuildByVariant(records),
            recent,
            records[^1],
            recentRecords,
            trend.AsReadOnly(),
            diceSeries,
            (double)totalDuration / records.Count,
            (double)totalMoves / records.Count,
            (double)totalMistakes / records.Count,
            (double)totalHints / records.Count);
    }

    /// <summary>Режим записи с учётом старых файлов без поля <see cref="GameRecord.Mode"/>.</summary>
    /// <param name="record">Запись.</param>
    /// <returns>Имя режима.</returns>
    public static string ModeOf(GameRecord record) =>
        string.IsNullOrWhiteSpace(record.Mode) ? GameModes.Ai : record.Mode;

    private static IReadOnlyList<StatsBarItem> BuildByMode(IReadOnlyList<GameRecord> records)
    {
        var items = new List<StatsBarItem>();
        foreach (var mode in new[] { GameModes.Ai, GameModes.Friend, GameModes.Network })
        {
            var games = records.Where(record => ModeOf(record) == mode).ToList();
            if (games.Count == 0)
            {
                continue;
            }

            items.Add(new StatsBarItem(GameModes.Title(mode), games.Count(record => record.Won), games.Count(record => !record.Won)));
        }

        return items.AsReadOnly();
    }

    private static IReadOnlyList<StatsBarItem> BuildByLevel(IReadOnlyList<GameRecord> records)
    {
        var games = records.Where(record => ModeOf(record) == GameModes.Ai).ToList();
        if (games.Count == 0)
        {
            return Array.Empty<StatsBarItem>();
        }

        var order = Enumeration.GetAll<DifficultyLevel>()
            .Select((level, index) => (level.Name, index))
            .ToDictionary(pair => pair.Name, pair => pair.index);
        return games
            .GroupBy(record => record.Level)
            .OrderBy(group => order.TryGetValue(group.Key, out var index) ? index : int.MaxValue)
            .ThenBy(group => group.Key, StringComparer.Ordinal)
            .Select(group =>
            {
                var first = group.First();
                var title = string.IsNullOrWhiteSpace(first.LevelTitle) ? first.Level : first.LevelTitle;
                return new StatsBarItem(title, group.Count(record => record.Won), group.Count(record => !record.Won));
            })
            .ToList()
            .AsReadOnly();
    }

    private static IReadOnlyList<StatsBarItem> BuildByVariant(IReadOnlyList<GameRecord> records) =>
        records
            .GroupBy(record => record.Variant)
            .Select(group =>
            {
                var first = group.First();
                var title = string.IsNullOrWhiteSpace(first.VariantTitle) ? first.Variant : first.VariantTitle;
                return new StatsBarItem(title, group.Count(record => record.Won), group.Count(record => !record.Won));
            })
            .ToList()
            .AsReadOnly();
}
