using Nardy.AI;
using Nardy.AI.Onnx;
using Nardy.App.Services;
using Nardy.App.Tests.Support;
using Nardy.App.ViewModels;

namespace Nardy.App.Tests;

public sealed class EvaluatorCatalogTests
{
    private static byte[] Bytes(int tag) => new[] { (byte)tag };

    [Fact]
    public void Пара_contact_и_race_предпочтительнее_единой_сети()
    {
        var loader = new RecordingLoader();

        var result = EvaluatorCatalog.Build(loader, Bytes(1), Bytes(2), Bytes(3));

        Assert.True(result.IsSuccess);
        Assert.Equal(Bytes(1), loader.Contact);
        Assert.Equal(Bytes(2), loader.Race);
        Assert.Null(loader.Legacy);
    }

    [Fact]
    public void Без_пары_используется_единая_сеть()
    {
        var loader = new RecordingLoader();

        var result = EvaluatorCatalog.Build(loader, Bytes(1), null, Bytes(3));

        Assert.True(result.IsSuccess);
        Assert.Null(loader.Contact);
        Assert.Null(loader.Race);
        Assert.Equal(Bytes(3), loader.Unified);
    }

    [Fact]
    public void Отказ_загрузчика_даёт_отказ_с_причиной()
    {
        var loader = new RecordingLoader { Failure = "Модель не читается." };

        var result = EvaluatorCatalog.Build(loader, Bytes(1), Bytes(2), null);

        Assert.True(result.IsFailure);
        Assert.Contains("не читается", result.Error);
    }

    [Fact]
    public void Пустой_набор_моделей_даёт_отказ()
    {
        var loader = new RecordingLoader();

        var result = EvaluatorCatalog.Build(loader, null, null, null);

        Assert.True(result.IsFailure);
    }

    [Fact]
    public void Отдельная_модель_длинных_нард_передаётся_загрузчику()
    {
        var loader = new RecordingLoader();

        var result = EvaluatorCatalog.BuildLong(loader, Bytes(7));

        Assert.True(result.IsSuccess);
        Assert.Equal(Bytes(7), loader.Long);
        Assert.IsType<LongHeuristicEvaluator>(result.Value);
    }

    [Fact]
    public void Пустая_модель_длинных_нард_даёт_отказ()
    {
        var result = EvaluatorCatalog.BuildLong(new RecordingLoader(), null);

        Assert.True(result.IsFailure);
    }

    [Fact]
    public void Готовая_модель_длинных_нард_открывает_им_нейроуровни()
    {
        var chooser = new LevelChooser(Evaluators.For(NardyVariant.Long, isReady: true));

        Assert.Contains(chooser.GetAvailableLevels(NardyVariant.Long), option => option.Level == DifficultyLevel.Master);
        Assert.Null(chooser.GetModelHint(NardyVariant.Long));
    }

    [Fact]
    public void Подсказка_без_модели_длинных_нард_называет_long_onnx()
    {
        var chooser = new LevelChooser(Evaluators.None());

        Assert.Contains("models/long.onnx", chooser.GetModelHint(NardyVariant.Long)!, StringComparison.Ordinal);
    }

    [Fact]
    public void Готовый_оценщик_открывает_нейроуровни_и_убирает_подсказку()
    {
        var provider = new EvaluatorProvider(new Dictionary<NardyVariant, IPositionEvaluator>
        {
            [NardyVariant.Short] = new StubEvaluator(true),
        });

        var chooser = new LevelChooser(provider);

        Assert.Contains(chooser.GetAvailableLevels(NardyVariant.Short), option => option.Level == DifficultyLevel.Master);
        Assert.Null(chooser.GetModelHint(NardyVariant.Short));
    }

    [Fact]
    public void Неготовая_модель_прячет_нейроуровни_и_показывает_подсказку()
    {
        var chooser = new LevelChooser(Evaluators.For(NardyVariant.Short, isReady: false));

        Assert.DoesNotContain(chooser.GetAvailableLevels(NardyVariant.Short), option => option.Level.NeuralNetworkRequired);
        Assert.NotNull(chooser.GetModelHint(NardyVariant.Short));
    }

    [Fact]
    public void Нейроуровень_помечается_в_лобби_и_не_показывает_механику_в_сведениях()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, Evaluators.For(NardyVariant.Short, isReady: true));
        fixture.ViewModel.SelectedLevel = fixture.ViewModel.Levels.First(option => option.Level.NeuralNetworkRequired);
        fixture.ViewModel.NewGame();

        Assert.True(fixture.ViewModel.IsNeuralOpponent);
        Assert.DoesNotContain("нейро", fixture.ViewModel.OpponentInfoText);
    }

    [Fact]
    public void Обычный_уровень_не_помечается_как_нейро()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, Evaluators.For(NardyVariant.Short, isReady: true));
        fixture.ViewModel.SelectedLevel = fixture.ViewModel.Levels.First(option => option.Level == DifficultyLevel.Intermediate);
        fixture.ViewModel.NewGame();

        Assert.DoesNotContain("нейро", fixture.ViewModel.OpponentInfoText);
    }

    [Fact]
    public void Состояние_модели_сообщает_о_загрузке()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, Evaluators.For(NardyVariant.Short, isReady: true));

        Assert.Contains("загружена", fixture.ViewModel.ModelStatusText);
    }

    [Fact]
    public void Состояние_длинной_модели_не_называет_её_wildbg()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, Evaluators.For(NardyVariant.Long, isReady: true));
        fixture.ViewModel.SelectedVariant = fixture.ViewModel.Variants.First(option => option.Variant == NardyVariant.Long);

        Assert.Equal("Модель длинных нард загружена: доступны нейро-уровни (ориентир КМС).", fixture.ViewModel.ModelStatusText);
    }

    [Fact]
    public void Без_модели_состояние_пустое()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);

        Assert.Equal(string.Empty, fixture.ViewModel.ModelStatusText);
    }

    private sealed class RecordingLoader : IShortModelLoader
    {
        public string? Failure { get; init; }

        public byte[]? Contact { get; private set; }

        public byte[]? Race { get; private set; }

        public byte[]? Unified { get; private set; }

        public byte[]? Legacy { get; private set; }

        public byte[]? Long { get; private set; }

        public Result<IPositionEvaluator> LoadShort(byte[]? contact, byte[]? race, byte[]? unified, byte[]? legacy)
        {
            Contact = contact;
            Race = race;
            Unified = unified;
            Legacy = legacy;
            return Failure is not null
                ? Result<IPositionEvaluator>.Fail(Failure)
                : Result<IPositionEvaluator>.Ok(new StubEvaluator(true));
        }

        public Result<IPositionEvaluator> LoadLong(byte[]? model)
        {
            Long = model;
            return Failure is not null
                ? Result<IPositionEvaluator>.Fail(Failure)
                : Result<IPositionEvaluator>.Ok(new LongHeuristicEvaluator());
        }
    }
}
