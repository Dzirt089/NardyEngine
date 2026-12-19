using Microsoft.Extensions.Logging.Abstractions;
using Nardy.App.Services;

namespace Nardy.App.Tests;

/// <summary>История партий: файловое хранилище и итог по уровню (спека 19).</summary>
public sealed class GameHistoryTests : IDisposable
{
    private static readonly DateTimeOffset Moment = new(2026, 12, 19, 7, 30, 0, TimeSpan.Zero);
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "nardy-history-" + Guid.NewGuid().ToString("N"));

    private string FilePath => Path.Combine(_directory, "history.json");

    private GameHistoryStore Store() => new(FilePath, NullLogger<GameHistoryStore>.Instance);

    private static GameRecord Record(bool won, string level = "Novice") =>
        new(Moment, "Short", "Короткие", level, "Новичок", won, 20, 1, 2, 80, 75);

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void Файловая_история_возвращает_сохранённую_партию()
    {
        Store().Append(Record(won: true));

        Assert.Equal(Record(won: true), Store().Load().Single());
    }

    [Fact]
    public void Отсутствующий_файл_истории_читается_как_пустая_история()
    {
        Assert.Empty(Store().Load());
    }

    [Fact]
    public void Повреждённый_файл_истории_читается_как_пустая_история()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(FilePath, "{ не json");

        Assert.Empty(Store().Load());
    }

    [Fact]
    public void История_хранит_не_больше_предела_партий()
    {
        var store = new MemoryGameHistoryStore();
        for (var index = 0; index < GameHistory.MaxRecords + 5; index++)
        {
            store.Append(Record(won: true));
        }

        Assert.Equal(GameHistory.MaxRecords, store.Load().Count);
    }

    [Fact]
    public void Итог_по_уровню_считает_только_партии_этого_уровня()
    {
        var records = new[] { Record(won: true), Record(won: false), Record(won: true, level: "Master") };

        Assert.Equal(new LevelTally(1, 2), GameHistory.TallyFor(records, "Short", "Novice"));
    }
}
