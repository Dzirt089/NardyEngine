using Microsoft.Extensions.Logging.Abstractions;
using Nardy.App.Services;

namespace Nardy.App.Tests;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "nardy-settings-" + Guid.NewGuid().ToString("N"));

    private string FilePath => Path.Combine(_directory, "settings.json");

    private SettingsStore CreateStore(string? path = null) =>
        new(path ?? FilePath, NullLogger<SettingsStore>.Instance);

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void Сохранение_создаёт_каталог_и_файл()
    {
        var store = CreateStore();

        var saved = store.Save(AppSettings.Default);

        Assert.True(saved.IsSuccess && File.Exists(FilePath));
    }

    [Fact]
    public void Прочитанные_настройки_равны_сохранённым()
    {
        var store = CreateStore();
        var settings = new AppSettings("Long", "Novice", "Black", "Dark");
        store.Save(settings);

        var loaded = store.Load();

        Assert.Equal(settings, loaded.Value);
    }

    [Fact]
    public void Повторное_сохранение_заменяет_прежнее_значение()
    {
        var store = CreateStore();
        store.Save(new AppSettings("Short", "Novice", "White", "Light"));
        store.Save(new AppSettings("Long", "Learner", "Black", "Dark"));

        Assert.Equal("Learner", store.Load().Value.Level);
    }

    [Fact]
    public void Временный_файл_после_сохранения_не_остаётся()
    {
        var store = CreateStore();

        store.Save(AppSettings.Default);

        Assert.False(File.Exists(FilePath + ".tmp"));
    }

    [Fact]
    public void Отсутствующий_файл_даёт_отказ_с_причиной()
    {
        var store = CreateStore();

        var loaded = store.Load();

        Assert.True(loaded.IsFailure && loaded.Error.Length > 0);
    }

    [Fact]
    public void Повреждённый_файл_даёт_отказ_без_исключения()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(FilePath, "{ это не JSON ");
        var store = CreateStore();

        var loaded = store.Load();

        Assert.True(loaded.IsFailure);
    }

    [Fact]
    public void Пустой_объект_читается_с_пустыми_полями()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(FilePath, "{}");
        var store = CreateStore();

        var loaded = store.Load();

        Assert.Equal(new AppSettings(null, null, null, null), loaded.Value);
    }

    [Fact]
    public void Файл_занятый_другим_процессом_даёт_отказ_без_исключения()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(FilePath, "{}");
        using var locked = new FileStream(FilePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        var store = CreateStore();

        var loaded = store.Load();

        Assert.True(loaded.IsFailure);
    }

    [Fact]
    public void Запись_в_путь_под_обычным_файлом_даёт_отказ_без_исключения()
    {
        Directory.CreateDirectory(_directory);
        var blocker = Path.Combine(_directory, "занято");
        File.WriteAllText(blocker, "это файл, а не каталог");
        var store = CreateStore(Path.Combine(blocker, "settings.json"));

        var saved = store.Save(AppSettings.Default);

        Assert.True(saved.IsFailure && saved.Error.Length > 0);
    }

    [Fact]
    public void Пустой_путь_отклоняется()
    {
        Assert.Throws<ArgumentException>(() => new SettingsStore(" ", NullLogger<SettingsStore>.Instance));
    }

    [Fact]
    public void Память_возвращает_отказ_до_первого_сохранения()
    {
        var store = new MemorySettingsStore();

        Assert.True(store.Load().IsFailure);
    }

    [Fact]
    public void Память_возвращает_сохранённое()
    {
        var store = new MemorySettingsStore();
        store.Save(AppSettings.Default);

        Assert.Equal(AppSettings.Default, store.Load().Value);
    }
}
