namespace Nardy.Tests;

/// <summary>Тестовый оценщик с заданной функцией оценки; не зависит от модели.</summary>
internal sealed class StubEvaluator : IPositionEvaluator
{
    private readonly Func<Board, PlayerColor, float> _evaluate;

    public StubEvaluator(Func<Board, PlayerColor, float> evaluate, bool isReady = true)
    {
        _evaluate = evaluate;
        IsReady = isReady;
    }

    public bool IsReady { get; }

    public float Evaluate(Board board, PlayerColor player) => _evaluate(board, player);
}
