using Microsoft.Extensions.Logging.Abstractions;
using Nardy.App.Services;

namespace Nardy.App.Tests;

/// <summary>Поле «Уменьшить анимации» в settings.json: обратная совместимость со старыми файлами (спека 15, §7).</summary>
public sealed class SettingsReduceMotionTests : IDisposable
{
    private const string LegacyJson = "{ \"Variant\": \"Short\", \"Level\": \"Novice\", \"HumanColor\": \"White\", \"Theme\": \"Dark\" }";

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "nardy-motion-" + Guid.NewGuid().ToString("N"));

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
    public void Старый_файл_без_поля_читается_с_обычными_анимациями()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(FilePath, LegacyJson);

        Assert.False(CreateStore().Load().Value.ReduceMotion);
    }

    [Fact]
    public void Старый_файл_без_поля_сохраняет_прочие_настройки()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(FilePath, LegacyJson);

        Assert.Equal("Dark", CreateStore().Load().Value.Theme);
    }

    [Fact]
    public void Уменьшение_анимаций_переживает_сохранение_и_чтение()
    {
        var store = CreateStore();
        store.Save(AppSettings.Default with { ReduceMotion = true });

        Assert.True(store.Load().Value.ReduceMotion);
    }
}
