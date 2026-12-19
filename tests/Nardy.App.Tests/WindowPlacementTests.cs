using Microsoft.Extensions.Logging.Abstractions;
using Nardy.App.Services;

namespace Nardy.App.Tests;

/// <summary>Запоминание окна Desktop (спека 21, §4): подгонка положения под рабочую область и файловое хранилище.</summary>
public sealed class WindowPlacementTests
{
    private const double AreaWidth = 1920;
    private const double AreaHeight = 1040;

    [Fact]
    public void Подгонка_поднимает_слишком_маленький_размер_до_минимума()
    {
        var placement = new WindowPlacement(100, 100, 300, 200, Maximized: false);

        var fitted = placement.Fit(0, 0, AreaWidth, AreaHeight, 1);

        Assert.Equal((WindowPlacement.MinWidth, WindowPlacement.MinHeight), (fitted.Width, fitted.Height));
    }

    [Fact]
    public void Окно_внутри_рабочей_области_не_сдвигается()
    {
        var placement = new WindowPlacement(100, 100, 1180, 720, Maximized: false);

        var fitted = placement.Fit(0, 0, AreaWidth, AreaHeight, 1);

        Assert.Equal((100d, 100d, 1180d, 720d), (fitted.Left, fitted.Top, fitted.Width, fitted.Height));
    }

    [Fact]
    public void Окно_за_правым_краем_прижимается_внутрь()
    {
        var placement = new WindowPlacement(3000, 100, 1180, 720, Maximized: false);

        var fitted = placement.Fit(0, 0, AreaWidth, AreaHeight, 1);

        Assert.Equal(AreaWidth - 1180, fitted.Left);
    }

    [Fact]
    public void Окно_за_нижним_краем_прижимается_внутрь()
    {
        var placement = new WindowPlacement(100, 2000, 1180, 720, Maximized: false);

        var fitted = placement.Fit(0, 0, AreaWidth, AreaHeight, 1);

        Assert.Equal(AreaHeight - 720, fitted.Top);
    }

    [Fact]
    public void Окно_за_левой_границей_прижимается_к_нулю()
    {
        var placement = new WindowPlacement(-50, 100, 1180, 720, Maximized: false);

        var fitted = placement.Fit(0, 0, AreaWidth, AreaHeight, 1);

        Assert.Equal(0, fitted.Left);
    }

    [Fact]
    public void Окно_без_координат_центрируется()
    {
        var placement = new WindowPlacement(double.NaN, double.NaN, 1180, 720, Maximized: false);

        var fitted = placement.Fit(0, 0, AreaWidth, AreaHeight, 1);

        Assert.Equal(((AreaWidth - 1180) / 2, (AreaHeight - 720) / 2), (fitted.Left, fitted.Top));
    }

    [Fact]
    public void Окно_больше_экрана_прижимается_к_рабочей_области()
    {
        var placement = new WindowPlacement(0, 0, 3000, 2000, Maximized: false);

        var fitted = placement.Fit(0, 0, 1366, 768, 1);

        Assert.Equal((1366d, 768d), (fitted.Width, fitted.Height));
    }

    [Fact]
    public void Масштаб_экрана_учитывается_в_пикселях()
    {
        var placement = new WindowPlacement(2500, 100, 1180, 720, Maximized: false);

        var fitted = placement.Fit(0, 0, 2880, 1620, 1.5);

        Assert.Equal((2880 - (1180 * 1.5), 1180d), (fitted.Left, fitted.Width));
    }

    [Fact]
    public void Флаг_максимизации_подгонка_сохраняет()
    {
        var placement = new WindowPlacement(100, 100, 1180, 720, Maximized: true);

        var fitted = placement.Fit(0, 0, AreaWidth, AreaHeight, 1);

        Assert.True(fitted.Maximized);
    }
}

/// <summary>Файловое хранилище положения окна (window.json рядом с настройками, спека 21, §4).</summary>
public sealed class WindowPlacementStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "nardy-window-" + Guid.NewGuid().ToString("N"));

    private string FilePath => Path.Combine(_directory, "window.json");

    private static WindowPlacement Sample => new(100, 80, 1280, 800, Maximized: false);

    private WindowPlacementStore CreateStore(string? path = null) =>
        new(path ?? FilePath, NullLogger<WindowPlacementStore>.Instance);

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void Сохранённое_положение_читается()
    {
        var store = CreateStore();
        store.Save(Sample);

        Assert.Equal(Sample, store.Load().Value);
    }

    [Fact]
    public void Нет_файла_загрузка_даёт_отказ()
    {
        var store = CreateStore();

        Assert.True(store.Load().IsFailure);
    }

    [Fact]
    public void Битый_JSON_не_бросает_исключение()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(FilePath, "не json");
        var store = CreateStore();

        Assert.True(store.Load().IsFailure);
    }

    [Fact]
    public void После_сохранения_временного_файла_нет()
    {
        CreateStore().Save(Sample);

        Assert.False(File.Exists(FilePath + ".tmp"));
    }

    [Fact]
    public void Занятый_файл_сохранение_даёт_отказ()
    {
        Directory.CreateDirectory(_directory);
        using var lockedFile = new FileStream(FilePath, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
        var store = CreateStore();

        Assert.True(store.Save(Sample).IsFailure);
    }

    [Fact]
    public void Занятый_файл_не_перезаписывается()
    {
        Directory.CreateDirectory(_directory);
        using var lockedFile = new FileStream(FilePath, FileMode.Create, FileAccess.ReadWrite, FileShare.None);

        CreateStore().Save(Sample);

        Assert.Equal(0, lockedFile.Length);
    }

    [Fact]
    public void Память_возвращает_сохранённое()
    {
        var store = new MemoryWindowPlacementStore();
        store.Save(Sample);

        Assert.Equal(Sample, store.Load().Value);
    }

    [Fact]
    public void Память_без_сохранения_даёт_отказ()
    {
        var store = new MemoryWindowPlacementStore();

        Assert.True(store.Load().IsFailure);
    }
}
