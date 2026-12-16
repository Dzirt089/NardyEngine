namespace Nardy.App.Services;

/// <summary>Неизменяемая таблица «вариант — оценщик», собираемая головой при запуске.</summary>
public sealed class EvaluatorProvider : IEvaluatorProvider
{
    private readonly Dictionary<NardyVariant, IPositionEvaluator> _evaluators;

    /// <summary>Создаёт таблицу оценщиков.</summary>
    /// <param name="evaluators">Оценщики по вариантам; пустая таблица означает «моделей нет».</param>
    public EvaluatorProvider(IReadOnlyDictionary<NardyVariant, IPositionEvaluator> evaluators)
    {
        ArgumentNullException.ThrowIfNull(evaluators);
        _evaluators = new Dictionary<NardyVariant, IPositionEvaluator>(evaluators);
    }

    /// <inheritdoc />
    public IPositionEvaluator? GetEvaluator(NardyVariant variant)
    {
        ArgumentNullException.ThrowIfNull(variant);
        return _evaluators.GetValueOrDefault(variant);
    }
}
