using System.Globalization;
using Nardy.App.Services;

namespace Nardy.App.ViewModels;

/// <summary>Подробная сохраняемая статистика: сводка по режимам, уровням ИИ, вариантам и последним партиям (спека 37).</summary>
public sealed partial class MainViewModel
{
    private MatchStats _stats = MatchStats.Empty;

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

    /// <summary>Есть ли данные по уровням ИИ.</summary>
    public bool HasStatsLevels => _stats.ByLevel.Count > 0;

    /// <summary>Есть ли данные по вариантам.</summary>
    public bool HasStatsVariants => _stats.ByVariant.Count > 0;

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

    private void RefreshMatchStats()
    {
        _stats = MatchStatistics.Summarize(_records);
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
        OnPropertyChanged(nameof(HasStatsLevels));
        OnPropertyChanged(nameof(HasStatsVariants));
        OnPropertyChanged(nameof(StatsDetailsText));
    }
}
