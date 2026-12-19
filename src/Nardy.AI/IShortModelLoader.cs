namespace Nardy.AI;

/// <summary>
/// Порт загрузчика нейросетевой модели коротких нард (D-017): приложение знает только его,
/// а реализация поверх ONNX Runtime живёт в <c>Nardy.AI.Onnx</c> и не тянет ONNX в <c>Nardy.App</c>.
/// </summary>
public interface IShortModelLoader
{
    /// <summary>Загружает оценщик коротких нард из байтов моделей.</summary>
    /// <param name="contact">Байты сети contact (202 входа); <see langword="null"/>, если её нет.</param>
    /// <param name="race">Байты сети гонки (186 входов); <see langword="null"/>, если её нет.</param>
    /// <param name="unified">Байты единой сети v0008; <see langword="null"/>, если её нет.</param>
    /// <param name="legacy">Байты прежней модели контракта 03 (198 → 1); <see langword="null"/>, если её нет.</param>
    /// <returns>Готовый оценщик или причина отказа на русском.</returns>
    Result<IPositionEvaluator> LoadShort(byte[]? contact, byte[]? race, byte[]? unified, byte[]? legacy);

    /// <summary>Загружает оценщик длинных нард из байтов модели long.onnx (контракт 03, вход 198, выход 1).</summary>
    /// <param name="model">Байты модели длинных нард; <see langword="null"/>, если её нет.</param>
    /// <returns>Готовый оценщик или причина отказа на русском.</returns>
    Result<IPositionEvaluator> LoadLong(byte[]? model);
}
