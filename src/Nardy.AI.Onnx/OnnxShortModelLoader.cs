using Nardy.Core;

namespace Nardy.AI.Onnx;

/// <summary>
/// Реализация порта <see cref="IShortModelLoader"/> поверх ONNX Runtime: пара contact + race → <see cref="WildbgOnnxEvaluator"/>,
/// иначе единая сеть v0008 → тот же оценщик, иначе прежняя модель контракта 03 → <see cref="OnnxEvaluator"/>.
/// Единственное место, где приложение и головы встречаются с ONNX Runtime (D-017).
/// </summary>
public sealed class OnnxShortModelLoader : IShortModelLoader
{
    /// <inheritdoc />
    public Result<IPositionEvaluator> LoadShort(byte[]? contact, byte[]? race, byte[]? unified, byte[]? legacy)
    {
        if (contact is { Length: > 0 } && race is { Length: > 0 })
        {
            return LoadWildbg(contact, race);
        }

        if (unified is { Length: > 0 })
        {
            return LoadWildbg(unified, null);
        }

        if (legacy is { Length: > 0 })
        {
            return LoadLegacy(legacy);
        }

        return Result<IPositionEvaluator>.Fail("Модель коротких нард не задана.");
    }

    /// <inheritdoc />
    public Result<IPositionEvaluator> LoadLong(byte[]? model)
    {
        if (model is not { Length: > 0 })
        {
            return Result<IPositionEvaluator>.Fail("Модель длинных нард не задана.");
        }

        var evaluator = new OnnxEvaluator(NardyVariant.Long);
        var loaded = evaluator.LoadModel(model);
        if (loaded.IsFailure)
        {
            evaluator.Dispose();
            return Result<IPositionEvaluator>.Fail(loaded.Error);
        }

        return Result<IPositionEvaluator>.Ok(evaluator);
    }

    private static Result<IPositionEvaluator> LoadWildbg(byte[] contact, byte[]? race)
    {
        var evaluator = new WildbgOnnxEvaluator();
        var loaded = evaluator.LoadModels(contact, race);
        if (loaded.IsFailure)
        {
            evaluator.Dispose();
            return Result<IPositionEvaluator>.Fail(loaded.Error);
        }

        return Result<IPositionEvaluator>.Ok(evaluator);
    }

    private static Result<IPositionEvaluator> LoadLegacy(byte[] model)
    {
        var evaluator = new OnnxEvaluator();
        var loaded = evaluator.LoadModel(model);
        if (loaded.IsFailure)
        {
            evaluator.Dispose();
            return Result<IPositionEvaluator>.Fail(loaded.Error);
        }

        return Result<IPositionEvaluator>.Ok(evaluator);
    }
}
