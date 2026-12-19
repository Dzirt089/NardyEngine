using Microsoft.Extensions.Logging;
using Nardy.App.Services;
using Nardy.App.Tests.Support;

namespace Nardy.App.Tests;

/// <summary>Локальный журнал сбоев (спека 22, §2): файл crash-ГГГГММДД.log, запасной каталог, лимит файлов, ошибки не бросают.</summary>
public sealed class CrashLogTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "nardy-crash-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private static TimeProvider Clock =>
        new FixedTimeProvider(new DateTimeOffset(2026, 12, 19, 12, 30, 0, TimeSpan.FromHours(3)));

    private CrashLog CreateLog(params string[] directories) =>
        new(directories.Length == 0 ? new[] { _directory } : directories, Clock);

    [Fact]
    public void Сбой_пишется_в_файл_с_исключением()
    {
        CreateLog().Write("Проверка", new InvalidOperationException("бум"));

        var file = Directory.GetFiles(_directory, "crash-*.log")[0];

        Assert.Contains("бум", File.ReadAllText(file));
    }

    [Fact]
    public void Имя_файла_содержит_дату()
    {
        CreateLog().Write("Проверка", "сбой");

        Assert.True(File.Exists(Path.Combine(_directory, "crash-20261219.log")));
    }

    [Fact]
    public void Запись_создаёт_каталог()
    {
        var nested = Path.Combine(_directory, "logs");

        CreateLog(nested).Write("Проверка", "сбой");

        Assert.Single(Directory.GetFiles(nested, "crash-*.log"));
    }

    [Fact]
    public void Вторая_запись_дописывается_в_тот_же_файл()
    {
        var log = CreateLog();
        log.Write("Первая", "раз");
        log.Write("Вторая", "два");

        Assert.Contains("Вторая", File.ReadAllText(Path.Combine(_directory, "crash-20261219.log")));
    }

    [Fact]
    public void Лишние_файлы_сбоев_удаляются()
    {
        Directory.CreateDirectory(_directory);
        for (var day = 1; day <= 20; day++)
        {
            File.WriteAllText(Path.Combine(_directory, $"crash-202610{day:d2}.log"), "x");
        }

        CreateLog().Write("Проверка", "сбой");

        Assert.Equal(CrashLog.MaxFiles, Directory.GetFiles(_directory, "crash-*.log").Length);
    }

    [Fact]
    public void Недоступный_каталог_заменяется_запасным()
    {
        Directory.CreateDirectory(_directory);
        var blocked = Path.Combine(_directory, "blocked");
        File.WriteAllText(blocked, "файл вместо каталога");
        var fallback = Path.Combine(_directory, "fallback");

        var written = new CrashLog(new[] { Path.Combine(blocked, "logs"), fallback }, Clock).Write("Проверка", "сбой");

        Assert.True(written && Directory.GetFiles(fallback, "crash-*.log").Length == 1);
    }

    [Fact]
    public void Ошибка_записи_не_бросает_исключение()
    {
        Directory.CreateDirectory(_directory);
        var blocked = Path.Combine(_directory, "blocked");
        File.WriteAllText(blocked, "файл вместо каталога");
        var log = new CrashLog(new[] { Path.Combine(blocked, "logs") }, Clock);

        var written = log.Write("Проверка", "сбой");

        Assert.False(written);
    }

    [Fact]
    public void Журнал_ошибок_дублируется_в_файл_сбоев()
    {
        var log = CreateLog();
        using var provider = new CrashLogLogger(log);
        provider.CreateLogger("Категория").LogError("сломалось");

        Assert.Contains("сломалось", File.ReadAllText(Path.Combine(_directory, "crash-20261219.log")));
    }
}
