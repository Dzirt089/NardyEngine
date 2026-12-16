namespace Nardy.AI.Onnx;

/// <summary>Профиль модели: какому варианту нард соответствует и как называется файл в каталоге models/.</summary>
/// <param name="Variant">Вариант игры.</param>
/// <param name="FileName">Имя файла модели.</param>
public sealed record ModelProfile(NardyVariant Variant, string FileName)
{
    /// <summary>Профиль коротких нард по контракту 03 (198 входов, один выход): models/short.onnx.</summary>
    public static readonly ModelProfile Short = new(NardyVariant.Short, "short.onnx");

    /// <summary>Профиль длинных нард: models/long.onnx (модели пока нет).</summary>
    public static readonly ModelProfile Long = new(NardyVariant.Long, "long.onnx");

    /// <summary>Единая сеть wildbg v0008 (202 входа, 6 выходов) для всех позиций коротких нард: models/short-wildbg.onnx.</summary>
    public static readonly ModelProfile ShortWildbg = new(NardyVariant.Short, "short-wildbg.onnx");

    /// <summary>Сеть wildbg для позиций с контактом (202 входа, 6 выходов): models/short-wildbg-contact.onnx.</summary>
    public static readonly ModelProfile ShortWildbgContact = new(NardyVariant.Short, "short-wildbg-contact.onnx");

    /// <summary>Сеть wildbg для гоночных позиций (186 входов, 6 выходов): models/short-wildbg-race.onnx.</summary>
    public static readonly ModelProfile ShortWildbgRace = new(NardyVariant.Short, "short-wildbg-race.onnx");

    /// <summary>Профиль для варианта.</summary>
    /// <param name="variant">Вариант игры.</param>
    /// <returns>Профиль модели.</returns>
    public static ModelProfile ForVariant(NardyVariant variant)
    {
        ArgumentNullException.ThrowIfNull(variant);
        return ReferenceEquals(variant, NardyVariant.Short) ? Short : Long;
    }
}
