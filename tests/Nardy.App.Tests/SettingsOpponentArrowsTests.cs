using Microsoft.Extensions.Logging.Abstractions;
using Nardy.App.Services;

namespace Nardy.App.Tests;

/// <summary>Поле «Скрыть стрелки соперника» в settings.json: обратная совместимость со старыми файлами (этап 27).</summary>
public sealed class SettingsOpponentArrowsTests : IDisposable
{
    private const string LegacyJson = "{ \"Variant\": \"Short\", \"Level\": \"Novice\", \"HumanColor\": \"White\", \"Theme\": \"Dark\" }";

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "nardy-arrows-" + Guid.NewGuid().ToString("N"));

    private string FilePath => Path.Combine(_directory, "settings.json");

    private SettingsStore CreateStore() => new(FilePath, NullLogger<SettingsStore>.Instance);

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void Старый_файл_без_поля_показывает_стрелки_соперника()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(FilePath, LegacyJson);

        Assert.False(CreateStore().Load().Value.HideOpponentArrows);
    }

    [Fact]
    public void Скрытие_стрелок_соперника_переживает_сохранение_и_чтение()
    {
        var store = CreateStore();
        store.Save(AppSettings.Default with { HideOpponentArrows = true });

        Assert.True(store.Load().Value.HideOpponentArrows);
    }
}
