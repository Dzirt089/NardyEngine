using Nardy.AI;
using Nardy.Core;

namespace Nardy.App.Services;

/// <summary>
/// Сборка источника оценщиков из байтов моделей: выбор набора — пара contact + race, иначе единая сеть v0008,
/// иначе прежняя модель short.onnx. Чистая логика без ONNX Runtime: сам разбор моделей делает <see cref="IShortModelLoader"/>.
/// </summary>
public static class EvaluatorCatalog
{
    /// <summary>Строит источник оценщиков из байтов моделей коротких нард.</summary>
    /// <param name="loader">Загрузчик оценщика (реализуется в <c>Nardy.AI.Onnx</c>).</param>
    /// <param name="contact">Байты сети contact; может быть <see langword="null"/>.</param>
    /// <param name="race">Байты сети гоночных позиций; может быть <see langword="null"/>.</param>
    /// <param name="unified">Байты единой сети v0008; может быть <see langword="null"/>.</param>
    /// <param name="legacy">Байты прежней модели short.onnx; может быть <see langword="null"/>.</param>
    /// <returns>Источник оценщиков или отказ с причиной.</returns>
    public static Result<EvaluatorProvider> Build(
        IShortModelLoader loader,
        byte[]? contact,
        byte[]? race,
        byte[]? unified,
        byte[]? legacy = null)
    {
        ArgumentNullException.ThrowIfNull(loader);
        var hasPair = contact is { Length: > 0 } && race is { Length: > 0 };
        if (!hasPair && unified is not { Length: > 0 } && legacy is not { Length: > 0 })
        {
            return Result<EvaluatorProvider>.Fail("Модель коротких нард не найдена: нейросетевые уровни скрыты.");
        }

        var loadContact = hasPair ? contact : null;
        var loadRace = hasPair ? race : null;
        var loadUnified = hasPair ? null : unified;
        var loadLegacy = hasPair ? null : legacy;
        var loaded = loader.LoadShort(loadContact, loadRace, loadUnified, loadLegacy);
        if (loaded.IsFailure)
        {
            return Result<EvaluatorProvider>.Fail(loaded.Error);
        }

        var evaluators = new Dictionary<NardyVariant, IPositionEvaluator>
        {
            [NardyVariant.Short] = loaded.Value,
        };
        return Result<EvaluatorProvider>.Ok(new EvaluatorProvider(evaluators));
    }

    /// <summary>Загружает отдельный оценщик длинных нард из байтов long.onnx; пустые байты или ошибка — отказ.</summary>
    /// <param name="loader">Загрузчик оценщика (реализуется в <c>Nardy.AI.Onnx</c>).</param>
    /// <param name="longModel">Байты модели длинных нард; может быть <see langword="null"/>.</param>
    /// <returns>Оценщик длинных нард или отказ с причиной.</returns>
    public static Result<IPositionEvaluator> BuildLong(IShortModelLoader loader, byte[]? longModel)
    {
        ArgumentNullException.ThrowIfNull(loader);
        if (longModel is not { Length: > 0 })
        {
            return Result<IPositionEvaluator>.Fail("Модель длинных нард не найдена: нейросетевые уровни скрыты.");
        }

        return loader.LoadLong(longModel);
    }
}
