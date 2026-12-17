namespace Nardy.Tests;

public sealed class WildbgOnnxEvaluatorTests
{
    private const float Tolerance = 1e-4f;

    /// <summary>Позиции и эталонные оценки: onnxruntime (Python) на независимо закодированных входах, см. plans/06b-wildbg-adapter.md.</summary>
    private static readonly (string Name, Board Board, PlayerColor Player, float Single, float Pair)[] Reference =
    [
        ("старт, белые", Start(), Pos.White, 0.473254f, 0.460801f),
        ("старт, чёрные", Start(), Pos.Black, 0.473254f, 0.460801f),
        ("бар белых, оценка белых", WithBar(), Pos.White, 0.441450f, 0.436217f),
        ("бар белых, оценка чёрных", WithBar(), Pos.Black, 0.460645f, 0.503992f),
        ("гонка, белые", Race(), Pos.White, 0.302830f, 0.339569f),
        ("гонка, чёрные", Race(), Pos.Black, 0.302830f, 0.339569f),
        ("шесть шашек на пункте, белые", SixStack(), Pos.White, 0.468590f, 0.454332f),
        ("шесть шашек на пункте, чёрные", SixStack(), Pos.Black, 0.481136f, 0.462102f),
        ("бар чёрных, белые", BlackBar(), Pos.White, 0.784663f, 0.792088f),
        ("бар чёрных, чёрные", BlackBar(), Pos.Black, 0.221029f, 0.123396f),
    ];

    private static Board Start() => Fixtures.Start();

    private static Board WithBar() => Board.CreateEmpty()
        .WithPoint(Pos.P(24), Pos.White, 2).WithPoint(Pos.P(13), Pos.White, 4).WithPoint(Pos.P(8), Pos.White, 3)
        .WithPoint(Pos.P(6), Pos.White, 4).WithBar(Pos.White, 1).WithHome(Pos.White, 1)
        .WithPoint(Pos.P(1), Pos.Black, 2).WithPoint(Pos.P(12), Pos.Black, 5).WithPoint(Pos.P(17), Pos.Black, 3)
        .WithPoint(Pos.P(19), Pos.Black, 5);

    private static Board Race() => Board.CreateEmpty()
        .WithPoint(Pos.P(5), Pos.White, 3).WithPoint(Pos.P(3), Pos.White, 4).WithPoint(Pos.P(2), Pos.White, 4)
        .WithPoint(Pos.P(1), Pos.White, 2).WithHome(Pos.White, 2)
        .WithPoint(Pos.P(20), Pos.Black, 3).WithPoint(Pos.P(22), Pos.Black, 4).WithPoint(Pos.P(23), Pos.Black, 4)
        .WithPoint(Pos.P(24), Pos.Black, 2).WithHome(Pos.Black, 2);

    private static Board SixStack() => Board.CreateEmpty()
        .WithPoint(Pos.P(24), Pos.White, 2).WithPoint(Pos.P(13), Pos.White, 6).WithPoint(Pos.P(8), Pos.White, 4)
        .WithPoint(Pos.P(6), Pos.White, 3)
        .WithPoint(Pos.P(1), Pos.Black, 2).WithPoint(Pos.P(12), Pos.Black, 6).WithPoint(Pos.P(17), Pos.Black, 3)
        .WithPoint(Pos.P(19), Pos.Black, 4);

    private static Board BlackBar() => Board.CreateEmpty()
        .WithPoint(Pos.P(10), Pos.White, 3).WithPoint(Pos.P(8), Pos.White, 4).WithPoint(Pos.P(6), Pos.White, 4)
        .WithPoint(Pos.P(4), Pos.White, 2).WithPoint(Pos.P(1), Pos.White, 2)
        .WithPoint(Pos.P(20), Pos.Black, 5).WithPoint(Pos.P(22), Pos.Black, 4).WithPoint(Pos.P(23), Pos.Black, 3)
        .WithPoint(Pos.P(24), Pos.Black, 1).WithBar(Pos.Black, 2);

    private static Board AlmostWon() => Board.CreateEmpty()
        .WithPoint(Pos.P(2), Pos.White, 1).WithHome(Pos.White, 14)
        .WithPoint(Pos.P(12), Pos.Black, 5).WithPoint(Pos.P(17), Pos.Black, 5).WithPoint(Pos.P(19), Pos.Black, 5);

    private static string TempDirectory()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return directory;
    }

    // --- Загрузка из байтов (Android: модель лежит ассетом в APK) ---

    [WildbgModelFact(WildbgSet.Pair)]
    public void Пара_из_байтов_даёт_ту_же_оценку_что_файлы()
    {
        var contact = File.ReadAllBytes(WildbgModels.ContactPath!);
        var race = File.ReadAllBytes(WildbgModels.RacePath!);
        using var fromBytes = new WildbgOnnxEvaluator();
        using var fromFiles = WildbgModels.Load(WildbgSet.Pair);

        var loaded = fromBytes.LoadModels(contact, race);

        Assert.True(loaded.IsSuccess, loaded.Error);
        Assert.Equal(fromFiles.Evaluate(Start(), Pos.White), fromBytes.Evaluate(Start(), Pos.White), Tolerance);
    }

    [WildbgModelFact(WildbgSet.Single)]
    public void Единая_сеть_из_байтов_даёт_оценку_старта()
    {
        using var evaluator = new WildbgOnnxEvaluator();

        var loaded = evaluator.LoadModels(File.ReadAllBytes(WildbgModels.SinglePath!));

        Assert.True(loaded.IsSuccess, loaded.Error);
        Assert.Equal(0.473254f, evaluator.Evaluate(Start(), Pos.White), Tolerance);
    }

    [Fact]
    public void Пустые_байты_модели_дают_отказ()
    {
        using var evaluator = new WildbgOnnxEvaluator();

        Assert.True(evaluator.LoadModels(Array.Empty<byte>(), null).IsFailure);
    }

    [Fact]
    public void Битые_байты_модели_дают_отказ_без_исключения()
    {
        using var evaluator = new WildbgOnnxEvaluator();

        var result = evaluator.LoadModels(new byte[] { 1, 2, 3 }, null);

        Assert.True(result.IsFailure);
        Assert.False(evaluator.IsReady);
    }

    // --- Без настоящих моделей ---

    [Fact]
    public void Без_загрузки_оценщик_не_готов()
    {
        using var evaluator = new WildbgOnnxEvaluator();
        Assert.False(evaluator.IsReady);
    }

    [Fact]
    public void Без_загрузки_оценка_позиции_запрещена()
    {
        using var evaluator = new WildbgOnnxEvaluator();
        Assert.Throws<DomainException>(() => evaluator.Evaluate(Start(), Pos.White));
    }

    [Fact]
    public void Без_загрузки_выигранная_позиция_оценивается_единицей()
    {
        using var evaluator = new WildbgOnnxEvaluator();
        Assert.Equal(1f, evaluator.Evaluate(Board.CreateEmpty().WithHome(Pos.White, Board.CheckersPerPlayer), Pos.White));
    }

    [Fact]
    public void Без_загрузки_проигранная_позиция_оценивается_нулём()
    {
        using var evaluator = new WildbgOnnxEvaluator();
        Assert.Equal(0f, evaluator.Evaluate(Board.CreateEmpty().WithHome(Pos.Black, Board.CheckersPerPlayer), Pos.White));
    }

    [Fact]
    public void Отсутствующий_файл_даёт_отказ_без_исключения()
    {
        using var evaluator = new WildbgOnnxEvaluator();
        var result = evaluator.LoadModels(Path.Combine(TempDirectory(), "нет.onnx"));
        Assert.True(result.IsFailure);
    }

    [Fact]
    public void Пустой_путь_даёт_отказ()
    {
        using var evaluator = new WildbgOnnxEvaluator();
        Assert.True(evaluator.LoadModels(" ").IsFailure);
    }

    [Fact]
    public void Модель_контракта_03_на_198_входов_не_принимается()
    {
        using var evaluator = new WildbgOnnxEvaluator();
        Assert.True(evaluator.LoadModels(Fixtures.Linear).IsFailure);
    }

    [Fact]
    public void Модель_неверной_формы_не_принимается()
    {
        using var evaluator = new WildbgOnnxEvaluator();
        Assert.True(evaluator.LoadModels(Fixtures.WrongShape).IsFailure);
    }

    [Fact]
    public void После_отказа_оценщик_остаётся_неготовым()
    {
        using var evaluator = new WildbgOnnxEvaluator();
        evaluator.LoadModels(Fixtures.WrongShape);
        Assert.False(evaluator.IsReady);
    }

    [Fact]
    public void Файл_не_модель_даёт_отказ_с_сообщением_на_русском()
    {
        var directory = TempDirectory();
        var path = Path.Combine(directory, "мусор.onnx");
        File.WriteAllText(path, "не модель");
        try
        {
            using var evaluator = new WildbgOnnxEvaluator();
            var result = evaluator.LoadModels(path);
            Assert.Contains("модел", result.Error);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Пустой_каталог_не_содержит_моделей()
    {
        var directory = TempDirectory();
        try
        {
            Assert.False(WildbgOnnxEvaluator.HasModelFiles(directory));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Единая_сеть_в_каталоге_распознаётся()
    {
        var directory = TempDirectory();
        File.WriteAllBytes(Path.Combine(directory, "short-wildbg.onnx"), []);
        try
        {
            Assert.True(WildbgOnnxEvaluator.HasModelFiles(directory));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Контактная_сеть_без_гоночной_не_считается_набором()
    {
        var directory = TempDirectory();
        File.WriteAllBytes(Path.Combine(directory, "short-wildbg-contact.onnx"), []);
        try
        {
            Assert.False(WildbgOnnxEvaluator.HasModelFiles(directory));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Загрузка_из_пустого_каталога_даёт_отказ()
    {
        var directory = TempDirectory();
        try
        {
            using var evaluator = new WildbgOnnxEvaluator();
            Assert.True(evaluator.LoadFromDirectory(directory).IsFailure);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Загрузка_без_каталога_запрещена()
    {
        using var evaluator = new WildbgOnnxEvaluator();
        Assert.Throws<ArgumentException>(() => evaluator.LoadFromDirectory(" "));
    }

    [Fact]
    public void Оценка_без_позиции_запрещена()
    {
        using var evaluator = new WildbgOnnxEvaluator();
        Assert.Throws<ArgumentNullException>(() => evaluator.Evaluate(null!, Pos.White));
    }

    // --- Настоящие модели: единая сеть v0008 ---

    [WildbgModelFact(WildbgSet.Single)]
    public void Единая_сеть_загружается_и_готова()
    {
        using var evaluator = WildbgModels.Load(WildbgSet.Single);
        Assert.True(evaluator.IsReady);
    }

    [WildbgModelFact(WildbgSet.Single)]
    public void Единая_сеть_не_имеет_отдельной_гоночной()
    {
        using var evaluator = WildbgModels.Load(WildbgSet.Single);
        Assert.False(evaluator.HasRaceNetwork);
    }

    [WildbgModelFact(WildbgSet.Single)]
    public void Единая_сеть_даёт_оценки_в_диапазоне_от_нуля_до_единицы()
    {
        using var evaluator = WildbgModels.Load(WildbgSet.Single);
        Assert.All(Reference, item => Assert.InRange(evaluator.Evaluate(item.Board, item.Player), 0f, 1f));
    }

    [WildbgModelFact(WildbgSet.Single)]
    public void Единая_сеть_детерминирована()
    {
        using var evaluator = WildbgModels.Load(WildbgSet.Single);
        Assert.Equal(evaluator.Evaluate(Start(), Pos.White), evaluator.Evaluate(Start(), Pos.White));
    }

    [WildbgModelFact(WildbgSet.Single)]
    public void Единая_сеть_совпадает_с_эталоном_onnxruntime()
    {
        using var evaluator = WildbgModels.Load(WildbgSet.Single);
        Assert.All(Reference, item => Assert.Equal(item.Single, evaluator.Evaluate(item.Board, item.Player), Tolerance));
    }

    [WildbgModelFact(WildbgSet.Single)]
    public void Единая_сеть_почти_выигранную_позицию_оценивает_выше_девяти_десятых()
    {
        using var evaluator = WildbgModels.Load(WildbgSet.Single);
        Assert.True(evaluator.Evaluate(AlmostWon(), Pos.White) > 0.9f);
    }

    // --- Настоящие модели: пара contact + race ---

    [WildbgModelFact(WildbgSet.Pair)]
    public void Пара_сетей_загружается_и_готова()
    {
        using var evaluator = WildbgModels.Load(WildbgSet.Pair);
        Assert.True(evaluator.IsReady);
    }

    [WildbgModelFact(WildbgSet.Pair)]
    public void Пара_сетей_имеет_гоночную_сеть()
    {
        using var evaluator = WildbgModels.Load(WildbgSet.Pair);
        Assert.True(evaluator.HasRaceNetwork);
    }

    [WildbgModelFact(WildbgSet.Pair)]
    public void Пара_сетей_даёт_оценки_в_диапазоне_от_нуля_до_единицы()
    {
        using var evaluator = WildbgModels.Load(WildbgSet.Pair);
        Assert.All(Reference, item => Assert.InRange(evaluator.Evaluate(item.Board, item.Player), 0f, 1f));
    }

    [WildbgModelFact(WildbgSet.Pair)]
    public void Пара_сетей_детерминирована()
    {
        using var evaluator = WildbgModels.Load(WildbgSet.Pair);
        Assert.Equal(evaluator.Evaluate(Race(), Pos.White), evaluator.Evaluate(Race(), Pos.White));
    }

    [WildbgModelFact(WildbgSet.Pair)]
    public void Пара_сетей_совпадает_с_эталоном_onnxruntime()
    {
        using var evaluator = WildbgModels.Load(WildbgSet.Pair);
        Assert.All(Reference, item => Assert.Equal(item.Pair, evaluator.Evaluate(item.Board, item.Player), Tolerance));
    }

    [WildbgModelFact(WildbgSet.Pair)]
    public void Пара_сетей_на_гонке_отличается_от_контактной_сети()
    {
        using var pair = WildbgModels.Load(WildbgSet.Pair);
        using var contactOnly = new WildbgOnnxEvaluator();
        contactOnly.LoadModels(WildbgModels.ContactPath!);
        Assert.NotEqual(contactOnly.Evaluate(Race(), Pos.White), pair.Evaluate(Race(), Pos.White));
    }

    [WildbgModelFact(WildbgSet.Pair)]
    public void Пара_сетей_почти_выигранную_гонку_оценивает_выше_девяти_десятых()
    {
        using var evaluator = WildbgModels.Load(WildbgSet.Pair);
        Assert.True(evaluator.Evaluate(AlmostWon(), Pos.White) > 0.9f);
    }

    [WildbgModelFact(WildbgSet.Pair)]
    public void Загрузка_из_каталога_моделей_выбирает_пару()
    {
        using var evaluator = new WildbgOnnxEvaluator();
        var directory = Path.GetDirectoryName(WildbgModels.ContactPath)!;
        Assert.True(evaluator.LoadFromDirectory(directory).IsSuccess && evaluator.HasRaceNetwork);
    }
}
