using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Nardy.AI.Onnx;
using Nardy.App.Desktop.Logging;
using Nardy.App.Services;

namespace Nardy.App.Desktop;

/// <summary>
/// Регистрация оценщика коротких нард (D-003, D-009, D-017): если в models/ найдены сети wildbg (пара contact + race или единая
/// short-wildbg.onnx), нейроуровни становятся доступны. Резервный путь — прежняя модель short.onnx по контракту 03.
/// </summary>
internal static class EvaluatorSetup
{
    private const string ModelsFolder = "models";

    /// <summary>Ищет каталог models с моделью коротких нард рядом с программой и выше по дереву каталогов.</summary>
    /// <param name="startDirectory">Каталог, с которого начинается поиск.</param>
    /// <returns>Путь к каталогу models или <see langword="null"/>.</returns>
    public static string? FindModelsDirectory(string startDirectory)
    {
        var legacyFile = ModelProfile.ForVariant(NardyVariant.Short).FileName;
        for (var directory = new DirectoryInfo(startDirectory); directory is not null; directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, ModelsFolder);
            if (Directory.Exists(candidate)
                && (WildbgOnnxEvaluator.HasModelFiles(candidate) || File.Exists(Path.Combine(candidate, legacyFile))))
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>Создаёт таблицу оценщиков; для длинных нард модели нет (D-007). Ошибки загрузки логируются и приложение не роняют.</summary>
    /// <param name="startDirectory">Каталог, с которого начинается поиск models.</param>
    /// <param name="output">Куда сообщать о найденной или не найденной модели.</param>
    /// <param name="logger">Журнал; без него сообщения не пишутся.</param>
    /// <returns>Источник оценщиков для App.</returns>
    public static IEvaluatorProvider Create(string startDirectory, TextWriter output, ILogger? logger = null)
    {
        var log = logger ?? NullLogger.Instance;
        var modelsDirectory = FindModelsDirectory(startDirectory);
        if (modelsDirectory is null)
        {
            output.WriteLine("Модель коротких нард не найдена (models/short-wildbg.onnx): нейросетевые уровни скрыты.");
            DesktopLog.ModelNotFound(log);
            return EmptyProvider();
        }

        try
        {
            var contact = ReadIfExists(Path.Combine(modelsDirectory, ModelProfile.ShortWildbgContact.FileName));
            var race = ReadIfExists(Path.Combine(modelsDirectory, ModelProfile.ShortWildbgRace.FileName));
            var unified = ReadIfExists(Path.Combine(modelsDirectory, ModelProfile.ShortWildbg.FileName));
            var legacy = ReadIfExists(Path.Combine(modelsDirectory, ModelProfile.ForVariant(NardyVariant.Short).FileName));
            var loaded = EvaluatorCatalog.Build(new OnnxShortModelLoader(), contact, race, unified, legacy);
            if (loaded.IsSuccess)
            {
                output.WriteLine($"Модель коротких нард загружена: {modelsDirectory}");
                DesktopLog.ModelLoaded(log, modelsDirectory);
                return loaded.Value;
            }

            output.WriteLine($"Модель коротких нард не загружена ({loaded.Error}): нейросетевые уровни скрыты.");
            DesktopLog.ModelLoadFailed(log, loaded.Error);
        }
        catch (Exception ex)
        {
            // Родная библиотека ONNX Runtime может не загрузиться на конкретной системе; это не повод ронять игру.
            output.WriteLine("Не удалось загрузить ONNX Runtime: нейросетевые уровни скрыты.");
            DesktopLog.ModelRuntimeFailed(log, ex);
        }

        return EmptyProvider();
    }

    private static byte[]? ReadIfExists(string path) => File.Exists(path) ? File.ReadAllBytes(path) : null;

    private static EvaluatorProvider EmptyProvider() => new(new Dictionary<NardyVariant, IPositionEvaluator>());
}
