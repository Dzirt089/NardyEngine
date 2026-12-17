using Nardy.App.Services;
using Nardy.App.Tests.Support;

namespace Nardy.App.Tests;

public sealed class LevelChooserTests
{
    [Fact]
    public void Без_модели_нейросетевые_уровни_скрыты()
    {
        var chooser = new LevelChooser(Evaluators.None());

        var levels = chooser.GetAvailableLevels(NardyVariant.Short);

        Assert.DoesNotContain(levels, option => option.Level.NeuralNetworkRequired);
    }

    [Fact]
    public void Без_модели_остаются_все_уровни_без_нейросети()
    {
        var chooser = new LevelChooser(Evaluators.None());

        var levels = chooser.GetAvailableLevels(NardyVariant.Short);

        Assert.Equal(
            Enumeration.GetAll<DifficultyLevel>().Count(level => !level.NeuralNetworkRequired),
            levels.Count);
    }

    [Fact]
    public void С_готовой_моделью_нейросетевые_уровни_видны()
    {
        var chooser = new LevelChooser(Evaluators.For(NardyVariant.Short, isReady: true));

        var levels = chooser.GetAvailableLevels(NardyVariant.Short);

        Assert.Contains(levels, option => option.Level == DifficultyLevel.Master);
    }

    [Fact]
    public void С_неготовой_моделью_нейросетевые_уровни_скрыты()
    {
        var chooser = new LevelChooser(Evaluators.For(NardyVariant.Short, isReady: false));

        var levels = chooser.GetAvailableLevels(NardyVariant.Short);

        Assert.DoesNotContain(levels, option => option.Level.NeuralNetworkRequired);
    }

    [Fact]
    public void Модель_коротких_нард_не_открывает_нейроуровни_длинных()
    {
        var chooser = new LevelChooser(Evaluators.For(NardyVariant.Short, isReady: true));

        var levels = chooser.GetAvailableLevels(NardyVariant.Long);

        Assert.DoesNotContain(levels, option => option.Level.NeuralNetworkRequired);
    }

    [Fact]
    public void Недоступный_выбор_сбрасывается_на_10_кю()
    {
        var chooser = new LevelChooser(Evaluators.None());

        var resolved = chooser.ResolveSelection(NardyVariant.Short, DifficultyLevel.Master);

        Assert.Equal(DifficultyLevel.Intermediate, resolved);
    }

    [Fact]
    public void Отсутствующий_выбор_сбрасывается_на_10_кю()
    {
        var chooser = new LevelChooser(Evaluators.None());

        var resolved = chooser.ResolveSelection(NardyVariant.Short, null);

        Assert.Equal(DifficultyLevel.Intermediate, resolved);
    }

    [Fact]
    public void Доступный_выбор_сохраняется()
    {
        var chooser = new LevelChooser(Evaluators.None());

        var resolved = chooser.ResolveSelection(NardyVariant.Short, DifficultyLevel.Novice);

        Assert.Equal(DifficultyLevel.Novice, resolved);
    }

    [Fact]
    public void Нейроуровень_с_готовой_моделью_сохраняется()
    {
        var chooser = new LevelChooser(Evaluators.For(NardyVariant.Short, isReady: true));

        var resolved = chooser.ResolveSelection(NardyVariant.Short, DifficultyLevel.Master);

        Assert.Equal(DifficultyLevel.Master, resolved);
    }

    [Fact]
    public void Подпись_уровня_содержит_разряд_и_описание_через_слэш()
    {
        var chooser = new LevelChooser(Evaluators.None());

        var label = chooser.GetAvailableLevels(NardyVariant.Short).First(option => option.Level == DifficultyLevel.Novice).Label;

        Assert.Equal("Без разряда / Новичок", label);
    }

    [Fact]
    public void Подпись_нейроуровня_содержит_КМС_и_описание()
    {
        var chooser = new LevelChooser(Evaluators.For(NardyVariant.Short, isReady: true));

        var label = chooser.GetAvailableLevels(NardyVariant.Short).First(option => option.Level == DifficultyLevel.Master).Label;

        Assert.Equal("КМС / Гроссмейстер", label);
    }

    [Fact]
    public void Уровни_идут_от_слабого_к_сильному()
    {
        var chooser = new LevelChooser(Evaluators.For(NardyVariant.Short, isReady: true));

        var ranks = chooser.GetAvailableLevels(NardyVariant.Short).Select(option => option.Level.RankKyu).ToList();

        Assert.Equal(ranks.OrderByDescending(rank => rank), ranks);
    }

    [Fact]
    public void Пустой_источник_оценщиков_отклоняется()
    {
        Assert.Throws<ArgumentNullException>(() => new LevelChooser(null!));
    }
}
