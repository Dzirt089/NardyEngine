using Nardy.App.Services;

namespace Nardy.App.Tests;

/// <summary>Подробная статистика: сводка по истории, режимы, уровни ИИ, варианты и последние исходы (спека 37).</summary>
public sealed class MatchStatisticsTests
{
    private static readonly DateTimeOffset Moment = new(2026, 12, 25, 9, 0, 0, TimeSpan.Zero);

    private static GameRecord Record(bool won, string mode = GameModes.Ai, string level = "Novice", string levelTitle = "Новичок", string variant = "Short", string variantTitle = "Короткие нарды") =>
        new(Moment, variant, variantTitle, level, levelTitle, won, 20, 1, 2, 80, 75)
        {
            Mode = mode,
            DurationSeconds = 120,
            HintsUsed = 1,
        };

    [Fact]
    public void Пустая_история_даёт_пустую_сводку()
    {
        var stats = MatchStatistics.Summarize(Array.Empty<GameRecord>());

        Assert.Equal(0, stats.Games);
    }

    [Fact]
    public void Сводка_считает_победы_поражения_и_режимы()
    {
        var stats = MatchStatistics.Summarize(new[]
        {
            Record(won: true, mode: GameModes.Ai),
            Record(won: false, mode: GameModes.Friend),
            Record(won: true, mode: GameModes.Network),
            Record(won: false, mode: GameModes.Ai),
        });

        Assert.Equal((4, 2, 2, 2, 1, 1), (stats.Games, stats.Wins, stats.Losses, stats.AiGames, stats.FriendGames, stats.NetworkGames));
    }

    [Fact]
    public void Сводка_группирует_партии_с_ИИ_по_уровням()
    {
        var stats = MatchStatistics.Summarize(new[]
        {
            Record(won: true, level: "Novice", levelTitle: "Новичок"),
            Record(won: false, level: "Novice", levelTitle: "Новичок"),
            Record(won: true, level: "Master", levelTitle: "Мастер"),
            Record(won: true, mode: GameModes.Friend, level: string.Empty, levelTitle: string.Empty),
        });

        Assert.Equal(new[] { "Новичок", "Мастер" }, stats.ByLevel.Select(item => item.Label).ToArray());
        Assert.Equal(2, stats.ByLevel[0].Games);
        Assert.Equal(1, stats.ByLevel[0].Wins);
        Assert.Equal(1, stats.ByLevel[1].Wins);
    }

    [Fact]
    public void Сводка_группирует_партии_по_вариантам()
    {
        var stats = MatchStatistics.Summarize(new[]
        {
            Record(won: true, variant: "Short", variantTitle: "Короткие нарды"),
            Record(won: false, variant: "Long", variantTitle: "Длинные нарды"),
        });

        Assert.Equal(2, stats.ByVariant.Count);
        Assert.Contains(stats.ByVariant, item => item.Label == "Длинные нарды" && item.Games == 1);
    }

    [Fact]
    public void Старые_записи_без_режима_считаются_партиями_с_ИИ()
    {
        var legacy = new GameRecord(Moment, "Short", "Короткие", "Novice", "Новичок", true, 10, 0, 0, 50, 50);

        var stats = MatchStatistics.Summarize(new[] { legacy });

        Assert.Equal(1, stats.AiGames);
        Assert.Equal(GameModes.Ai, MatchStatistics.ModeOf(legacy));
    }

    [Fact]
    public void Последние_исходы_берут_последние_двенадцать_партий()
    {
        var records = Enumerable.Range(0, 20).Select(index => Record(won: index % 2 == 0)).ToList();

        var stats = MatchStatistics.Summarize(records);

        Assert.Equal(MatchStatistics.RecentOutcomesShown, stats.Recent.Count);
        Assert.False(stats.Recent[^1].Won);
    }

    [Fact]
    public void Сводка_суммирует_длительность_ходы_и_подсказки()
    {
        var stats = MatchStatistics.Summarize(new[] { Record(won: true), Record(won: false) });

        Assert.Equal(240, stats.TotalDurationSeconds);
        Assert.Equal(40, stats.TotalMoves);
        Assert.Equal(2, stats.TotalHints);
    }

    [Fact]
    public void Сводка_берёт_последнюю_партию_и_последние_пять_записей()
    {
        var records = Enumerable.Range(0, 7).Select(index => Record(won: index % 2 == 0, mode: index == 6 ? GameModes.Network : GameModes.Ai)).ToArray();

        var stats = MatchStatistics.Summarize(records);

        Assert.Same(records[^1], stats.LastGame);
        Assert.Equal(5, stats.RecentRecords.Count);
        Assert.Same(records[^1], stats.RecentRecords[0]);
        Assert.Same(records[2], stats.RecentRecords[4]);
    }

    [Fact]
    public void Тренд_побед_накопительный_по_последним_двадцати_партиям()
    {
        var records = new[]
        {
            Record(won: true),
            Record(won: false),
            Record(won: true),
            Record(won: true),
        };

        var stats = MatchStatistics.Summarize(records);

        Assert.Equal(4, stats.WinRateTrend.Count);
        Assert.Equal(100, stats.WinRateTrend[0].WinRatePercent);
        Assert.Equal(50, stats.WinRateTrend[1].WinRatePercent);
        Assert.Equal(75, stats.WinRateTrend[3].WinRatePercent);
    }

    [Fact]
    public void Серия_кубиков_берёт_последние_двенадцать_партий()
    {
        var records = Enumerable.Range(0, 15)
            .Select(index => Record(won: true) with { HumanDicePips = index, OpponentDicePips = 100 + index })
            .ToArray();

        var stats = MatchStatistics.Summarize(records);

        Assert.Equal(12, stats.DiceSeries.Count);
        Assert.Equal(3, stats.DiceSeries[0].HumanPips);
        Assert.Equal(114, stats.DiceSeries[^1].OpponentPips);
    }

    [Fact]
    public void Средние_показатели_считаются_по_истории()
    {
        var stats = MatchStatistics.Summarize(new[] { Record(won: true), Record(won: false) });

        Assert.Equal(120, stats.AverageDurationSeconds);
        Assert.Equal(20, stats.AverageMoves);
        Assert.Equal(3, stats.AverageMistakes);
        Assert.Equal(1, stats.AverageHints);
    }
}
