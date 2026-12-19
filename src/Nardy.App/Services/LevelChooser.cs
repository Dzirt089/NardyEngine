namespace Nardy.App.Services;

/// <summary>
/// Выбор уровня сложности: перечисляет уровни, доступные для варианта, и прячет нейросетевые, пока нет готового оценщика
/// (D-003, D-007). Недоступный выбор сбрасывается на 10 кю. Для скрытых уровней даёт подсказку, что нужно для их включения.
/// </summary>
public sealed class LevelChooser
{
    /// <summary>Относительный путь к модели коротких нард, который показывается пользователю.</summary>
    public const string ShortModelPath = "models/short-wildbg.onnx";

    /// <summary>Относительный путь к модели длинных нард, который показывается пользователю.</summary>
    public const string LongModelPath = "models/long.onnx";

    private readonly IEvaluatorProvider _evaluators;

    /// <summary>Создаёт сервис.</summary>
    /// <param name="evaluators">Источник оценщиков по вариантам.</param>
    public LevelChooser(IEvaluatorProvider evaluators)
    {
        ArgumentNullException.ThrowIfNull(evaluators);
        _evaluators = evaluators;
    }

    /// <summary>Уровень по умолчанию и уровень сброса — 10 кю (играет без нейросети).</summary>
    public static DifficultyLevel DefaultLevel => DifficultyLevel.Intermediate;

    /// <summary>Уровни, доступные для варианта, от слабых к сильным.</summary>
    /// <param name="variant">Вариант нард.</param>
    /// <returns>Неизменяемый список вариантов выбора.</returns>
    public IReadOnlyList<LevelOption> GetAvailableLevels(NardyVariant variant)
    {
        ArgumentNullException.ThrowIfNull(variant);
        var neuralAvailable = IsNeuralAvailable(variant);

        return Enumeration.GetAll<DifficultyLevel>()
            .Where(level => neuralAvailable || !level.NeuralNetworkRequired)
            .OrderByDescending(level => level.RankKyu)
            .Select(level => new LevelOption(level, level.DisplayLabel))
            .ToList()
            .AsReadOnly();
    }

    /// <summary>Проверяет выбор: недоступный (или отсутствующий) уровень заменяется на 10 кю.</summary>
    /// <param name="variant">Вариант нард.</param>
    /// <param name="selected">Выбранный ранее уровень.</param>
    /// <returns>Допустимый уровень.</returns>
    public DifficultyLevel ResolveSelection(NardyVariant variant, DifficultyLevel? selected)
    {
        var available = GetAvailableLevels(variant);
        return selected is not null && available.Any(option => option.Level == selected)
            ? selected
            : DefaultLevel;
    }

    /// <summary>
    /// Подсказка, почему часть уровней скрыта. Есть, только если у варианта бывают нейросетевые уровни, а оценщик не готов.
    /// Для коротких нард называет models/short-wildbg.onnx, для длинных — models/long.onnx.
    /// </summary>
    /// <param name="variant">Вариант нард.</param>
    /// <returns>Текст подсказки или <see langword="null"/>, если скрытых уровней нет.</returns>
    public string? GetModelHint(NardyVariant variant)
    {
        ArgumentNullException.ThrowIfNull(variant);
        if (IsNeuralAvailable(variant))
        {
            return null;
        }

        var weakestHidden = Enumeration.GetAll<DifficultyLevel>()
            .Where(level => level.NeuralNetworkRequired)
            .OrderByDescending(level => level.RankKyu)
            .FirstOrDefault();
        if (weakestHidden is null)
        {
            return null;
        }

        var path = variant == NardyVariant.Short ? ShortModelPath : LongModelPath;
        return $"Уровни от «{weakestHidden.DisplayLabel}» и выше требуют файл {path} в папке models.";
    }

    private bool IsNeuralAvailable(NardyVariant variant) => _evaluators.GetEvaluator(variant) is { IsReady: true };
}
