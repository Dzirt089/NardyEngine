using Nardy.App.Services;

namespace Nardy.App.Tests.Support;

/// <summary>Оценщик-заглушка с заданной готовностью.</summary>
internal sealed class StubEvaluator : IPositionEvaluator
{
    public StubEvaluator(bool isReady)
    {
        IsReady = isReady;
    }

    public bool IsReady { get; }

    public float Evaluate(Board board, PlayerColor player) => 0f;
}

/// <summary>Фабрики источников оценщиков для тестов.</summary>
internal static class Evaluators
{
    public static IEvaluatorProvider None() => new EvaluatorProvider(new Dictionary<NardyVariant, IPositionEvaluator>());

    public static IEvaluatorProvider For(NardyVariant variant, bool isReady) =>
        new EvaluatorProvider(new Dictionary<NardyVariant, IPositionEvaluator> { [variant] = new StubEvaluator(isReady) });
}
