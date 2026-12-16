namespace Nardy.App.Services;

/// <summary>Выдаёт оценщик позиции для варианта нард. App не знает, откуда он взялся: модель загружает голова (D-009).</summary>
public interface IEvaluatorProvider
{
    /// <summary>Оценщик для варианта.</summary>
    /// <param name="variant">Вариант нард.</param>
    /// <returns>Оценщик или <see langword="null"/>, если для варианта модели нет.</returns>
    IPositionEvaluator? GetEvaluator(NardyVariant variant);
}
