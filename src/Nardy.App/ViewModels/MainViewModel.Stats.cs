using System.Globalization;
using Nardy.App.Services;

namespace Nardy.App.ViewModels;

/// <summary>Подробная сохраняемая статистика: сводка, графики и карточка последней партии в стиле итога (спеки 37, 39).</summary>
public sealed partial class MainViewModel
{
    private MatchStats _stats = MatchStats.Empty;
    private IReadOnlyList<PipSample> _statsDiceSeries = Array.Empty<PipSample>();
    private IReadOnlyList<PipSample> _lastGamePips = Array.Empty<PipSample>();
    private IReadOnlyList<string> _statsRecentRows = Array.Empty<string>();

    /// <summary>Есть ли сыгранные партии для показа статистики.</summary>
    public bool HasStats => _stats.Games > 0;

    /// <summary>Всего партий числом.</summary>
    public string StatsGamesText => _stats.Games.ToString(CultureInfo.CurrentCulture);

    /// <summary>Побед числом.</summary>
    public string StatsWinsText => _stats.Wins.ToString(CultureInfo.CurrentCulture);

    /// <summary>Поражений числом.</summary>
    public string StatsLossesText => _stats.Losses.ToString(CultureInfo.CurrentCulture);

    /// <summary>Побед для кольцевой диаграммы.</summary>
    public int StatsWinsValue => _stats.Wins;

    /// <summary>Поражений для кольцевой диаграммы.</summary>
    public int StatsLossesValue => _stats.Losses;

    /// <summary>Доля побед в процентах.</summary>
    public string StatsWinRateText => _stats.Games == 0
        ? "—"
        : string.Create(CultureInfo.CurrentCulture, $"{_stats.WinRate * 100:0}%");

    /// <summary>Итоги по режимам для столбчатой диаграммы.</summary>
    public IReadOnlyList<StatsBarItem> StatsModeItems => _stats.ByMode;

    /// <summary>Итоги по уровням ИИ для столбчатой диаграммы.</summary>
    public IReadOnlyList<StatsBarItem> StatsLevelItems => _stats.ByLevel;

    /// <summary>Итоги по вариантам нард для столбчатой диаграммы.</summary>
    public IReadOnlyList<StatsBarItem> StatsVariantItems => _stats.ByVariant;

    /// <summary>Последние исходы для графика динамики.</summary>
    public IReadOnlyList<StatsOutcome> StatsRecentOutcomes => _stats.Recent;

    /// <summary>Накопительная доля побед по последним партиям для линейного графика.</summary>
    public IReadOnlyList<StatsTrendPoint> StatsWinRateTrend => _stats.WinRateTrend;

    /// <summary>Очки кубиков человека и соперника по последним партиям для графика.</summary>
    public IReadOnlyList<PipSample> StatsDiceSeries => _statsDiceSeries;

    /// <summary>Последние партии строками: дата, режим, итог, ходы, ошибки.</summary>
    public IReadOnlyList<string> StatsRecentRows => _statsRecentRows;

    /// <summary>Есть ли данные по уровням ИИ.</summary>
    public bool HasStatsLevels => _stats.ByLevel.Count > 0;

    /// <summary>Есть ли данные по вариантам.</summary>
    public bool HasStatsVariants => _stats.ByVariant.Count > 0;

    /// <summary>Средняя длительность партии.</summary>
    public string StatsAverageDurationText => FormatDuration((int)Math.Round(_stats.AverageDurationSeconds));

    /// <summary>Среднее число шагов на партию.</summary>
    public string StatsAverageMovesText => _stats.AverageMoves.ToString("0.#", CultureInfo.CurrentCulture);

    /// <summary>Среднее число ошибок и неточностей на партию.</summary>
    public string StatsAverageMistakesText => _stats.AverageMistakes.ToString("0.#", CultureInfo.CurrentCulture);

    /// <summary>Среднее число подсказок на партию.</summary>
    public string StatsAverageHintsText => _stats.AverageHints.ToString("0.#", CultureInfo.CurrentCulture);

    /// <summary>Подробности числом: длительность, ходы, подсказки.</summary>
    public string StatsDetailsText
    {
        get
        {
            var totalMinutes = _stats.TotalDurationSeconds / 60;
            var hours = totalMinutes / 60;
            var minutes = totalMinutes % 60;
            var averageMoves = _stats.Games == 0 ? 0 : _stats.TotalMoves / _stats.Games;
            return string.Create(
                CultureInfo.CurrentCulture,
                $"Сыграно: {_stats.Games} · время: {hours} ч {minutes} мин · ходов всего: {_stats.TotalMoves} (в среднем {averageMoves}) · подсказок: {_stats.TotalHints}");
        }
    }

    /// <summary>Есть ли последняя партия для карточки в стиле итога.</summary>
    public bool HasLastGame => _stats.LastGame is not null;

    /// <summary>Есть ли у последней партии история пипсов для графика.</summary>
    public bool HasLastGamePips => _lastGamePips.Count >= 2;

    /// <summary>История пипсов последней партии.</summary>
    public IReadOnlyList<PipSample> LastGamePips => _lastGamePips;

    /// <summary>Заголовок карточки последней партии: дата, режим, уровень ИИ.</summary>
    public string LastGameTitleText
    {
        get
        {
            if (_stats.LastGame is not { } game)
            {
                return string.Empty;
            }

            var mode = GameModes.Title(MatchStatistics.ModeOf(game));
            var level = string.IsNullOrWhiteSpace(game.LevelTitle) ? string.Empty : $" · {game.LevelTitle}";
            return string.Create(CultureInfo.CurrentCulture, $"Последняя партия · {FormatGameDate(game)} · {mode}{level}");
        }
    }

    /// <summary>Итог последней партии: «Победа»/«Поражение» или «Победа белых/чёрных».</summary>
    public string LastGameResultText
    {
        get
        {
            if (_stats.LastGame is not { } game)
            {
                return string.Empty;
            }

            if (MatchStatistics.ModeOf(game) == GameModes.Friend)
            {
                return game.Won ? "Победа белых" : "Победа чёрных";
            }

            return game.Won ? "Победа" : "Поражение";
        }
    }

    /// <summary>Подробности последней партии: ходы, сбитые, длительность.</summary>
    public string LastGameDetailsText
    {
        get
        {
            if (_stats.LastGame is not { } game)
            {
                return string.Empty;
            }

            var friend = MatchStatistics.ModeOf(game) == GameModes.Friend;
            var first = friend ? "Белые" : "вы";
            var second = friend ? "Чёрные" : "соперник";
            return string.Create(
                CultureInfo.CurrentCulture,
                $"Ходов: {game.Moves} · сбито шашек: {first} {game.HitsHuman}, {second} {game.HitsOpponent} · длительность {FormatDuration(game.DurationSeconds)}");
        }
    }

    /// <summary>Строка наставника по последней партии.</summary>
    public string LastGameMentorText =>
        _stats.LastGame is { } game
            ? string.Create(CultureInfo.CurrentCulture, $"Наставник — ошибок {game.Mistakes}, неточностей {game.Inaccuracies}, подсказок {game.HintsUsed}")
            : string.Empty;

    /// <summary>Удача кубиков последней партии (в стиле итога после партии).</summary>
    public string LastGameDiceText
    {
        get
        {
            if (_stats.LastGame is not { } game)
            {
                return string.Empty;
            }

            var friend = MatchStatistics.ModeOf(game) == GameModes.Friend;
            var difference = game.HumanDicePips - game.OpponentDicePips;
            return friend
                ? string.Create(
                    CultureInfo.CurrentCulture,
                    $"Кубики: Белые выбросили {game.HumanDicePips}, Чёрные {game.OpponentDicePips} (разница {difference:+0;-0;0})")
                : string.Create(
                    CultureInfo.CurrentCulture,
                    $"Кубики: вы выбросили {game.HumanDicePips}, соперник {game.OpponentDicePips} (разница {difference:+0;-0;0})");
        }
    }

    /// <summary>Броски и дубли последней партии.</summary>
    public string LastGameRollsText
    {
        get
        {
            if (_stats.LastGame is not { } game)
            {
                return string.Empty;
            }

            var friend = MatchStatistics.ModeOf(game) == GameModes.Friend;
            var first = friend ? "Белые" : "вы";
            var second = friend ? "Чёрные" : "соперник";
            return string.Create(
                CultureInfo.CurrentCulture,
                $"Броски: {first} {game.RollsHuman} (дублей {game.DoublesHuman}) · {second} {game.RollsOpponent} (дублей {game.DoublesOpponent})");
        }
    }

    /// <summary>Подпись первой линии графика последней партии.</summary>
    public string LastGameLegendFirst => _stats.LastGame is { } game && MatchStatistics.ModeOf(game) == GameModes.Friend ? "Белые" : "вы";

    /// <summary>Подпись второй линии графика последней партии.</summary>
    public string LastGameLegendSecond => _stats.LastGame is { } game && MatchStatistics.ModeOf(game) == GameModes.Friend ? "Чёрные" : "соперник";

    private void RefreshMatchStats()
    {
        _stats = MatchStatistics.Summarize(_records);
        _statsDiceSeries = _stats.DiceSeries
            .Select(point => new PipSample(point.HumanPips, point.OpponentPips))
            .ToList()
            .AsReadOnly();
        _lastGamePips = _stats.LastGame is { PipHistory: { Length: > 0 } history }
            ? history.Select(point => new PipSample(point.Human, point.Opponent)).ToList().AsReadOnly()
            : Array.Empty<PipSample>();
        _statsRecentRows = BuildStatsRecentRows();
        OnPropertyChanged(nameof(HasStats));
        OnPropertyChanged(nameof(StatsGamesText));
        OnPropertyChanged(nameof(StatsWinsText));
        OnPropertyChanged(nameof(StatsLossesText));
        OnPropertyChanged(nameof(StatsWinsValue));
        OnPropertyChanged(nameof(StatsLossesValue));
        OnPropertyChanged(nameof(StatsWinRateText));
        OnPropertyChanged(nameof(StatsModeItems));
        OnPropertyChanged(nameof(StatsLevelItems));
        OnPropertyChanged(nameof(StatsVariantItems));
        OnPropertyChanged(nameof(StatsRecentOutcomes));
        OnPropertyChanged(nameof(StatsWinRateTrend));
        OnPropertyChanged(nameof(StatsDiceSeries));
        OnPropertyChanged(nameof(StatsRecentRows));
        OnPropertyChanged(nameof(HasStatsLevels));
        OnPropertyChanged(nameof(HasStatsVariants));
        OnPropertyChanged(nameof(StatsAverageDurationText));
        OnPropertyChanged(nameof(StatsAverageMovesText));
        OnPropertyChanged(nameof(StatsAverageMistakesText));
        OnPropertyChanged(nameof(StatsAverageHintsText));
        OnPropertyChanged(nameof(StatsDetailsText));
        OnPropertyChanged(nameof(HasLastGame));
        OnPropertyChanged(nameof(HasLastGamePips));
        OnPropertyChanged(nameof(LastGamePips));
        OnPropertyChanged(nameof(LastGameTitleText));
        OnPropertyChanged(nameof(LastGameResultText));
        OnPropertyChanged(nameof(LastGameDetailsText));
        OnPropertyChanged(nameof(LastGameMentorText));
        OnPropertyChanged(nameof(LastGameDiceText));
        OnPropertyChanged(nameof(LastGameRollsText));
        OnPropertyChanged(nameof(LastGameLegendFirst));
        OnPropertyChanged(nameof(LastGameLegendSecond));
    }

    private IReadOnlyList<string> BuildStatsRecentRows()
    {
        var rows = new List<string>(_stats.RecentRecords.Count);
        foreach (var game in _stats.RecentRecords)
        {
            var mode = GameModes.Title(MatchStatistics.ModeOf(game));
            var level = string.IsNullOrWhiteSpace(game.LevelTitle) ? string.Empty : $" · {game.LevelTitle}";
            var result = MatchStatistics.ModeOf(game) == GameModes.Friend
                ? (game.Won ? "победа белых" : "победа чёрных")
                : (game.Won ? "победа" : "поражение");
            rows.Add(string.Create(
                CultureInfo.CurrentCulture,
                $"{FormatGameDate(game)} · {mode}{level} · {result} · ходов {game.Moves} · ошибок {game.Mistakes + game.Inaccuracies}"));
        }

        return rows.AsReadOnly();
    }

    private string FormatGameDate(GameRecord game) =>
        TimeZoneInfo.ConvertTime(game.FinishedAt, _time.LocalTimeZone).ToString("dd.MM HH:mm", CultureInfo.InvariantCulture);

    private static string FormatDuration(int seconds)
    {
        var safe = Math.Max(0, seconds);
        var minutes = safe / 60;
        var rest = safe % 60;
        if (minutes >= 60)
        {
            return string.Create(CultureInfo.CurrentCulture, $"{minutes / 60} ч {minutes % 60} мин");
        }

        return string.Create(CultureInfo.InvariantCulture, $"{minutes}:{rest:00}");
    }
}
