namespace Nardy.Tests;

/// <summary>Пути к синтетическим ONNX-фикстурам (копируются в каталог тестов).</summary>
internal static class Fixtures
{
    public static string Linear => Path.Combine(AppContext.BaseDirectory, "Fixtures", "linear-198.onnx");

    public static string WrongShape => Path.Combine(AppContext.BaseDirectory, "Fixtures", "wrong-shape-10.onnx");

    public static OnnxEvaluator LoadedEvaluator()
    {
        var evaluator = new OnnxEvaluator();
        var result = evaluator.LoadModel(Linear);
        if (result.IsFailure)
        {
            throw new InvalidOperationException(result.Error);
        }

        return evaluator;
    }

    public static Board Start() => Pos.Rules().CreateInitialBoard();
}
