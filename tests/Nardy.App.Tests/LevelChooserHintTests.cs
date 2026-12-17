using Nardy.App.Services;
using Nardy.App.Tests.Support;

namespace Nardy.App.Tests;

public sealed class LevelChooserHintTests
{
    private const string ExpectedShortHint = "Уровни от «КМС / Сильный любитель» и выше требуют файл models/short-wildbg.onnx в папке models.";

    [Fact]
    public void Без_модели_подсказка_коротких_нард_называет_файл_и_папку()
    {
        var chooser = new LevelChooser(Evaluators.None());

        Assert.Equal(ExpectedShortHint, chooser.GetModelHint(NardyVariant.Short));
    }

    [Fact]
    public void С_неготовой_моделью_подсказка_остаётся()
    {
        var chooser = new LevelChooser(Evaluators.For(NardyVariant.Short, isReady: false));

        Assert.Equal(ExpectedShortHint, chooser.GetModelHint(NardyVariant.Short));
    }

    [Fact]
    public void С_готовой_моделью_подсказки_нет()
    {
        var chooser = new LevelChooser(Evaluators.For(NardyVariant.Short, isReady: true));

        Assert.Null(chooser.GetModelHint(NardyVariant.Short));
    }

    [Fact]
    public void Подсказка_называет_самый_слабый_скрытый_уровень()
    {
        var chooser = new LevelChooser(Evaluators.None());
        var weakestHidden = Enumeration.GetAll<DifficultyLevel>()
            .Where(level => level.NeuralNetworkRequired)
            .OrderByDescending(level => level.RankKyu)
            .First();

        Assert.Contains(weakestHidden.DisplayLabel, chooser.GetModelHint(NardyVariant.Short));
    }

    [Fact]
    public void Подсказка_длинных_нард_не_отправляет_искать_файл_коротких()
    {
        var chooser = new LevelChooser(Evaluators.None());

        Assert.DoesNotContain("short.onnx", chooser.GetModelHint(NardyVariant.Long));
    }

    [Fact]
    public void Модель_коротких_нард_не_убирает_подсказку_длинных()
    {
        var chooser = new LevelChooser(Evaluators.For(NardyVariant.Short, isReady: true));

        Assert.NotNull(chooser.GetModelHint(NardyVariant.Long));
    }

    [Fact]
    public void Подсказка_и_скрытые_уровни_согласованы()
    {
        var chooser = new LevelChooser(Evaluators.None());

        var hidden = chooser.GetAvailableLevels(NardyVariant.Short).Any(option => option.Level.NeuralNetworkRequired);

        Assert.False(hidden);
    }

    [Fact]
    public void Пустой_вариант_в_подсказке_отклоняется()
    {
        var chooser = new LevelChooser(Evaluators.None());

        Assert.Throws<ArgumentNullException>(() => chooser.GetModelHint(null!));
    }

    [Fact]
    public void Модель_представления_показывает_подсказку_без_модели()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);

        Assert.Equal(ExpectedShortHint, fixture.ViewModel.ModelHint);
    }

    [Fact]
    public void Модель_представления_скрывает_подсказку_с_готовой_моделью()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, Evaluators.For(NardyVariant.Short, isReady: true));

        Assert.False(fixture.ViewModel.HasModelHint);
    }

    [Fact]
    public void Смена_варианта_уведомляет_об_изменении_подсказки()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        var changed = new List<string?>();
        fixture.ViewModel.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        fixture.ViewModel.SelectedVariant = fixture.ViewModel.Variants.First(option => option.Variant == NardyVariant.Long);

        Assert.Contains(nameof(fixture.ViewModel.ModelHint), changed);
    }
}
