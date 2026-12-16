using Nardy.App.Services;
using Nardy.App.Tests.Support;

namespace Nardy.App.Tests;

public sealed class MainViewModelSettingsTests
{
    private static ViewModelFixture FixtureWith(AppSettings stored, IEvaluatorProvider? evaluators = null)
    {
        var settings = new MemorySettingsStore();
        settings.Save(stored);
        return new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, evaluators, settings);
    }

    [Fact]
    public void Сохранённый_вариант_применяется_при_создании()
    {
        var fixture = FixtureWith(new AppSettings("Long", "Novice", "White", "Light"));

        Assert.Equal(NardyVariant.Long, fixture.ViewModel.SelectedVariant.Variant);
    }

    [Fact]
    public void Сохранённый_уровень_применяется_при_создании()
    {
        var fixture = FixtureWith(new AppSettings("Short", "Novice", "White", "Light"));

        Assert.Equal(DifficultyLevel.Novice, fixture.ViewModel.SelectedLevel.Level);
    }

    [Fact]
    public void Сохранённая_тёмная_тема_применяется_при_создании()
    {
        var fixture = FixtureWith(new AppSettings("Short", "Novice", "White", "Dark"));

        Assert.True(fixture.ViewModel.IsDarkTheme);
    }

    [Fact]
    public void Сохранённый_цвет_применяется_при_создании()
    {
        var fixture = FixtureWith(new AppSettings("Short", "Novice", "Black", "Light"));

        Assert.Equal(PlayerColor.Black, fixture.ViewModel.HumanColor.Color);
    }

    [Fact]
    public void Неизвестные_значения_заменяются_значениями_по_умолчанию()
    {
        var fixture = FixtureWith(new AppSettings("Мусор", "Мусор", "Мусор", "Мусор"));

        Assert.Equal(
            (NardyVariant.Short, DifficultyLevel.Intermediate, PlayerColor.White, false),
            (fixture.ViewModel.SelectedVariant.Variant, fixture.ViewModel.SelectedLevel.Level, fixture.ViewModel.HumanColor.Color, fixture.ViewModel.IsDarkTheme));
    }

    [Fact]
    public void Пустые_поля_настроек_заменяются_значениями_по_умолчанию()
    {
        var fixture = FixtureWith(new AppSettings(null, null, null, null));

        Assert.Equal(DifficultyLevel.Intermediate, fixture.ViewModel.SelectedLevel.Level);
    }

    [Fact]
    public void Нейроуровень_из_настроек_без_модели_сбрасывается_на_10_кю()
    {
        var fixture = FixtureWith(new AppSettings("Short", "Master", "White", "Light"));

        Assert.Equal(DifficultyLevel.Intermediate, fixture.ViewModel.SelectedLevel.Level);
    }

    [Fact]
    public void Нейроуровень_из_настроек_с_готовой_моделью_сохраняется()
    {
        var fixture = FixtureWith(new AppSettings("Short", "Master", "White", "Light"), Evaluators.For(NardyVariant.Short, isReady: true));

        Assert.Equal(DifficultyLevel.Master, fixture.ViewModel.SelectedLevel.Level);
    }

    [Fact]
    public void Нейроуровень_для_длинных_нард_из_настроек_сбрасывается_на_10_кю()
    {
        var fixture = FixtureWith(
            new AppSettings("Long", "Master", "White", "Light"),
            Evaluators.For(NardyVariant.Short, isReady: true));

        Assert.Equal(DifficultyLevel.Intermediate, fixture.ViewModel.SelectedLevel.Level);
    }

    [Fact]
    public void Смена_уровня_сохраняется()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);

        fixture.ViewModel.SelectedLevel = fixture.ViewModel.Levels[0];

        Assert.Equal(DifficultyLevel.Novice.Name, fixture.Settings.Load().Value.Level);
    }

    [Fact]
    public void Смена_варианта_сохраняется()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);

        fixture.ViewModel.SelectedVariant = fixture.ViewModel.Variants.First(option => option.Variant == NardyVariant.Long);

        Assert.Equal("Long", fixture.Settings.Load().Value.Variant);
    }

    [Fact]
    public void Смена_темы_сохраняется_и_уведомляет()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        var changed = new List<string?>();
        fixture.ViewModel.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        fixture.ViewModel.SelectedTheme = fixture.ViewModel.Themes.First(option => option.Theme == AppTheme.Dark);

        Assert.True(changed.Contains(nameof(fixture.ViewModel.IsDarkTheme)) && fixture.Settings.Load().Value.Theme == "Dark");
    }

    [Fact]
    public void Загрузка_настроек_ничего_не_пишет_обратно()
    {
        var failing = new FailingSettingsStore();

        _ = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, settings: failing);

        Assert.Equal(0, failing.SaveAttempts);
    }

    [Fact]
    public void Отказ_хранилища_при_чтении_даёт_значения_по_умолчанию()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, settings: new FailingSettingsStore());

        Assert.Equal(DifficultyLevel.Intermediate, fixture.ViewModel.SelectedLevel.Level);
    }

    [Fact]
    public void Отказ_хранилища_при_записи_не_роняет_модель()
    {
        var failing = new FailingSettingsStore();
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, settings: failing);

        fixture.ViewModel.SelectedLevel = fixture.ViewModel.Levels[0];

        Assert.Equal(1, failing.SaveAttempts);
    }
}
