namespace Nardy.App.Services;

/// <summary>
/// Хранилище настроек. Отказ доступа, порча файла и его отсутствие — ожидаемые исходы: они возвращаются как
/// <see cref="Result"/>, исключений наружу не бросаются (backend.md §3).
/// </summary>
public interface ISettingsStore
{
    /// <summary>Читает настройки.</summary>
    /// <returns>Настройки или отказ с причиной (файла нет, он повреждён, нет доступа).</returns>
    Result<AppSettings> Load();

    /// <summary>Сохраняет настройки.</summary>
    /// <param name="settings">Что сохранить.</param>
    /// <returns>Успех или отказ с причиной.</returns>
    Result Save(AppSettings settings);
}
