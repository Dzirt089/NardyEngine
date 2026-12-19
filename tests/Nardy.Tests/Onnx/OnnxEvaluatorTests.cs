namespace Nardy.Tests;

public sealed class OnnxEvaluatorTests
{
    private static string MissingPath() => Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "absent.onnx");

    [Fact]
    public void Отсутствующий_файл_даёт_отказ_а_не_исключение()
    {
        using var evaluator = new OnnxEvaluator();
        Assert.True(evaluator.LoadModel(MissingPath()).IsFailure);
    }

    [Fact]
    public void Отказ_при_отсутствии_файла_называет_причину()
    {
        using var evaluator = new OnnxEvaluator();
        Assert.Contains("не найден", evaluator.LoadModel(MissingPath()).Error);
    }

    [Fact]
    public void Пустой_путь_даёт_отказ()
    {
        using var evaluator = new OnnxEvaluator();
        Assert.True(evaluator.LoadModel(string.Empty).IsFailure);
    }

    [Fact]
    public void Файл_не_в_формате_ONNX_даёт_отказ_без_исключения()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".onnx");
        File.WriteAllText(path, "это не модель");
        try
        {
            using var evaluator = new OnnxEvaluator();
            Assert.True(evaluator.LoadModel(path).IsFailure);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Модель_с_другой_формой_входа_отвергается()
    {
        using var evaluator = new OnnxEvaluator();
        Assert.True(evaluator.LoadModel(Fixtures.WrongShape).IsFailure);
    }

    [Fact]
    public void Отказ_по_форме_входа_называет_ожидаемую_форму()
    {
        using var evaluator = new OnnxEvaluator();
        Assert.Contains("198", evaluator.LoadModel(Fixtures.WrongShape).Error);
    }

    [Fact]
    public void До_загрузки_оценщик_не_готов()
    {
        using var evaluator = new OnnxEvaluator();
        Assert.False(evaluator.IsReady);
    }

    [Fact]
    public void После_отказа_загрузки_оценщик_не_готов()
    {
        using var evaluator = new OnnxEvaluator();
        evaluator.LoadModel(MissingPath());
        Assert.False(evaluator.IsReady);
    }

    [Fact]
    public void После_успешной_загрузки_оценщик_готов()
    {
        using var evaluator = Fixtures.LoadedEvaluator();
        Assert.True(evaluator.IsReady);
    }

    [Fact]
    public void Неудачная_перезагрузка_сохраняет_прежнюю_модель()
    {
        using var evaluator = Fixtures.LoadedEvaluator();
        evaluator.LoadModel(MissingPath());
        Assert.True(evaluator.IsReady);
    }

    [Fact]
    public void Оценка_до_загрузки_модели_нарушает_инвариант()
    {
        using var evaluator = new OnnxEvaluator();
        Assert.Throws<DomainException>(() => evaluator.Evaluate(Fixtures.Start(), Pos.White));
    }

    [Fact]
    public void Оценка_начальной_позиции_лежит_в_диапазоне_от_нуля_до_единицы()
    {
        using var evaluator = Fixtures.LoadedEvaluator();
        var value = evaluator.Evaluate(Fixtures.Start(), Pos.White);
        Assert.InRange(value, 0f, 1f);
    }

    [Fact]
    public void Оценка_симметричной_позиции_равна_половине()
    {
        using var evaluator = Fixtures.LoadedEvaluator();
        Assert.Equal(0.5f, evaluator.Evaluate(Fixtures.Start(), Pos.White), 4);
    }

    [Fact]
    public void Оценка_в_диапазоне_для_крайней_позиции()
    {
        using var evaluator = Fixtures.LoadedEvaluator();
        var board = Board.CreateEmpty().WithHome(Pos.White, 14).WithPoint(Pos.P(1), Pos.White, 1)
            .WithPoint(Pos.P(24), Pos.Black, 15);
        Assert.InRange(evaluator.Evaluate(board, Pos.White), 0f, 1f);
    }

    [Fact]
    public void Шашка_игрока_на_баре_снижает_его_оценку()
    {
        using var evaluator = Fixtures.LoadedEvaluator();
        var start = Fixtures.Start();
        var worse = start.WithPoint(Pos.P(24), Pos.White, 1).WithBar(Pos.White, 1);
        Assert.True(evaluator.Evaluate(worse, Pos.White) < evaluator.Evaluate(start, Pos.White));
    }

    [Fact]
    public void Оценка_одной_позиции_для_двух_игроков_в_сумме_даёт_единицу()
    {
        using var evaluator = Fixtures.LoadedEvaluator();
        var board = Fixtures.Start().WithPoint(Pos.P(24), Pos.White, 1).WithBar(Pos.White, 1);
        var sum = evaluator.Evaluate(board, Pos.White) + evaluator.Evaluate(board, Pos.Black);
        Assert.Equal(1f, sum, 4);
    }

    [Fact]
    public void Победа_игрока_оценивается_единицей()
    {
        using var evaluator = Fixtures.LoadedEvaluator();
        var board = Board.CreateEmpty().WithHome(Pos.White, 15).WithPoint(Pos.P(1), Pos.Black, 1);
        Assert.Equal(1f, evaluator.Evaluate(board, Pos.White));
    }

    [Fact]
    public void Победа_соперника_оценивается_нулём()
    {
        using var evaluator = Fixtures.LoadedEvaluator();
        var board = Board.CreateEmpty().WithHome(Pos.White, 15).WithPoint(Pos.P(1), Pos.Black, 1);
        Assert.Equal(0f, evaluator.Evaluate(board, Pos.Black));
    }

    [Fact]
    public void Оценка_без_позиции_запрещена()
    {
        using var evaluator = Fixtures.LoadedEvaluator();
        Assert.Throws<ArgumentNullException>(() => evaluator.Evaluate(null!, Pos.White));
    }

    [Fact]
    public void Оценка_без_игрока_запрещена()
    {
        using var evaluator = Fixtures.LoadedEvaluator();
        Assert.Throws<ArgumentNullException>(() => evaluator.Evaluate(Fixtures.Start(), null!));
    }

    [Fact]
    public void Повторная_оценка_той_же_позиции_даёт_то_же_число()
    {
        using var evaluator = Fixtures.LoadedEvaluator();
        var board = Fixtures.Start().WithPoint(Pos.P(24), Pos.White, 1).WithBar(Pos.White, 1);
        Assert.Equal(evaluator.Evaluate(board, Pos.White), evaluator.Evaluate(board, Pos.White));
    }

    [Fact]
    public void После_освобождения_оценщик_не_готов()
    {
        var evaluator = Fixtures.LoadedEvaluator();
        evaluator.Dispose();
        Assert.False(evaluator.IsReady);
    }

    [ModelFact]
    public void Настоящая_модель_short_onnx_загружается()
    {
        using var evaluator = new OnnxEvaluator();
        var result = evaluator.LoadModel(ModelFactAttribute.FindModel(ModelFactAttribute.ShortModelFile)!);
        Assert.True(result.IsSuccess, result.Error);
    }

    [Fact]
    public void Пустые_байты_модели_дают_отказ()
    {
        using var evaluator = new OnnxEvaluator();

        Assert.True(evaluator.LoadModel(Array.Empty<byte>()).IsFailure);
    }

    [WildbgModelFact(WildbgSet.Single)]
    public void Модель_wildbg_не_подходит_под_контракт_198_к_1()
    {
        using var evaluator = new OnnxEvaluator();

        var result = evaluator.LoadModel(File.ReadAllBytes(WildbgModels.SinglePath!));

        Assert.True(result.IsFailure);
        Assert.Contains("198", result.Error);
    }

    [Fact]
    public void Длинный_кодировщик_ставит_шашки_чёрных_по_длинной_нумерации()
    {
        var board = new LongRules().CreateInitialBoard();

        var input = LongPositionEncoder.Encode(board, Pos.White);

        // У Чёрных голова — пункт 12, это собственный номер 24: блок соперника начинается со 96 + 4*23 = 188.
        Assert.Equal(new[] { 1f, 1f, 1f, 6f }, input[188..192]);
        Assert.Equal(0f, input[96 + (4 * 12)]);
    }

    [Fact]
    public void Длинный_кодировщик_симметричен_для_обоих_цветов()
    {
        var board = new LongRules().CreateInitialBoard();

        Assert.Equal(LongPositionEncoder.Encode(board, Pos.White), LongPositionEncoder.Encode(board, Pos.Black));
    }

    [Fact]
    public void Оценщик_длинных_нард_использует_длинный_кодировщик()
    {
        var board = new LongRules().CreateInitialBoard();
        using var shortEvaluator = Fixtures.LoadedEvaluator();
        using var longEvaluator = new OnnxEvaluator(NardyVariant.Long);
        Assert.True(longEvaluator.LoadModel(Fixtures.Linear).IsSuccess);

        Assert.NotEqual(shortEvaluator.Evaluate(board, Pos.White), longEvaluator.Evaluate(board, Pos.White));
    }

    [ModelFact(ModelFactAttribute.LongModelFile)]
    public void Настоящая_модель_long_onnx_загружается_и_даёт_оценку_длинных_нард()
    {
        using var evaluator = new OnnxEvaluator(NardyVariant.Long);
        var result = evaluator.LoadModel(ModelFactAttribute.FindModel(ModelFactAttribute.LongModelFile)!);

        Assert.True(result.IsSuccess, result.Error);
        Assert.InRange(evaluator.Evaluate(new LongRules().CreateInitialBoard(), Pos.White), 0f, 1f);
    }

    [ModelFact]
    public void Настоящая_модель_short_onnx_даёт_оценку_в_диапазоне()
    {
        using var evaluator = new OnnxEvaluator();
        evaluator.LoadModel(ModelFactAttribute.FindModel(ModelFactAttribute.ShortModelFile)!);
        Assert.InRange(evaluator.Evaluate(Fixtures.Start(), Pos.White), 0f, 1f);
    }
}
