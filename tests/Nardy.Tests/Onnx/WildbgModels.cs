namespace Nardy.Tests;

/// <summary>Какой набор файлов wildbg нужен тесту.</summary>
public enum WildbgSet
{
    /// <summary>Единая сеть v0008: models/short-wildbg.onnx.</summary>
    Single,

    /// <summary>Пара contact + race: models/short-wildbg-contact.onnx и models/short-wildbg-race.onnx.</summary>
    Pair,
}

/// <summary>Поиск и загрузка настоящих моделей wildbg для тестов (файлов в git нет, models/README.md).</summary>
internal static class WildbgModels
{
    public static string? SinglePath => ModelFactAttribute.FindModel(ModelProfile.ShortWildbg.FileName);

    public static string? ContactPath => ModelFactAttribute.FindModel(ModelProfile.ShortWildbgContact.FileName);

    public static string? RacePath => ModelFactAttribute.FindModel(ModelProfile.ShortWildbgRace.FileName);

    public static bool IsAvailable(WildbgSet set) =>
        set == WildbgSet.Single ? SinglePath is not null : ContactPath is not null && RacePath is not null;

    public static WildbgOnnxEvaluator Load(WildbgSet set)
    {
        var evaluator = new WildbgOnnxEvaluator();
        var result = set == WildbgSet.Single
            ? evaluator.LoadModels(SinglePath!)
            : evaluator.LoadModels(ContactPath!, RacePath);
        if (result.IsFailure)
        {
            throw new InvalidOperationException(result.Error);
        }

        return evaluator;
    }
}

/// <summary>Тест, требующий настоящие модели wildbg; пропускается, если файлов нет (например, в CI).</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class WildbgModelFactAttribute : FactAttribute
{
    /// <summary>Создаёт атрибут для набора файлов.</summary>
    /// <param name="set">Нужный набор моделей.</param>
    public WildbgModelFactAttribute(WildbgSet set)
    {
        if (!WildbgModels.IsAvailable(set))
        {
            Skip = set == WildbgSet.Single
                ? "Файл models/short-wildbg.onnx не найден: модели в git не хранятся (models/README.md)."
                : "Файлы models/short-wildbg-contact.onnx и models/short-wildbg-race.onnx не найдены: модели в git не хранятся (models/README.md).";
        }
    }
}
