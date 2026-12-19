using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Nardy.AI.Onnx;
using Nardy.App.Desktop.Logging;
using Nardy.App.Services;

namespace Nardy.App.Desktop;

/// <summary>
/// Регистрация оценщиков (D-003, D-009, D-017, спека 25): короткие нарды — сети wildbg или прежняя модель short.onnx,
/// длинные — собственная обученная модель models/long.onnx. Ошибка одной модели не отключает другую.
/// </summary>
internal static class EvaluatorSetup
{
    private const string ModelsFolder = "models";

    /// <summary>Ищет каталог models с файлами моделей рядом с программой и выше по дереву каталогов.</summary>
    /// <param name="startDirectory">Каталог, с которого начинается поиск.</param>
    /// <returns>Путь к каталогу models или <see langword="null"/>.</returns>
    public static string? FindModelsDirectory(string startDirectory)
    {
        var legacyShort = ModelProfile.ForVariant(NardyVariant.Short).FileName;
        var longFile = ModelProfile.ForVariant(NardyVariant.Long).FileName;
        for (var directory = new DirectoryInfo(startDirectory); directory is not null; directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, ModelsFolder);
            if (Directory.Exists(candidate)
                && (WildbgOnnxEvaluator.HasModelFiles(candidate)
                    || File.Exists(Path.Combine(candidate, legacyShort))
                    || File.Exists(Path.Combine(candidate, longFile))))
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>Создаёт таблицу оценщиков из найденных моделей; ошибки загрузки логируются и приложение не роняют.</summary>
    /// <param name="startDirectory">Каталог, с которого начинается поиск models.</param>
    /// <param name="output">Куда сообщать о найденных или не найденных моделях.</param>
    /// <param name="logger">Журнал; без него сообщения не пишутся.</param>
    /// <returns>Источник оценщиков для App.</returns>
    public static IEvaluatorProvider Create(string startDirectory, TextWriter output, ILogger? logger = null)
    {
        var log = logger ?? NullLogger.Instance;
        var modelsDirectory = FindModelsDirectory(startDirectory);
        if (modelsDirectory is null)
        {
            output.WriteLine("Модели не найдены (models/short-wildbg.onnx и models/long.onnx): нейросетевые уровни скрыты.");
            DesktopLog.ModelNotFound(log);
            return EmptyProvider();
        }

        var evaluators = new Dictionary<NardyVariant, IPositionEvaluator>();
        try
        {
            var loader = new OnnxShortModelLoader();
            var contact = ReadIfExists(Path.Combine(modelsDirectory, ModelProfile.ShortWildbgContact.FileName));
            var race = ReadIfExists(Path.Combine(modelsDirectory, ModelProfile.ShortWildbgRace.FileName));
            var unified = ReadIfExists(Path.Combine(modelsDirectory, ModelProfile.ShortWildbg.FileName));
            var legacy = ReadIfExists(Path.Combine(modelsDirectory, ModelProfile.ForVariant(NardyVariant.Short).FileName));
            var loadedShort = EvaluatorCatalog.Build(loader, contact, race, unified, legacy);
            if (loadedShort.IsSuccess)
            {
                evaluators[NardyVariant.Short] = loadedShort.Value.GetEvaluator(NardyVariant.Short)!;
                output.WriteLine($"Модель коротких нард загружена: {modelsDirectory}");
                DesktopLog.ModelLoaded(log, modelsDirectory);
            }
            else
            {
                output.WriteLine($"Модель коротких нард не загружена ({loadedShort.Error}): нейросетевые уровни коротких нард скрыты.");
                DesktopLog.ModelLoadFailed(log, loadedShort.Error);
            }

            var longBytes = ReadIfExists(Path.Combine(modelsDirectory, ModelProfile.ForVariant(NardyVariant.Long).FileName));
            if (longBytes is not null)
            {
                var loadedLong = EvaluatorCatalog.BuildLong(loader, longBytes);
                if (loadedLong.IsSuccess)
                {
                    evaluators[NardyVariant.Long] = loadedLong.Value;
                    output.WriteLine($"Модель длинных нард загружена: {modelsDirectory}");
                }
                else
                {
                    output.WriteLine($"Модель длинных нард не загружена ({loadedLong.Error}): нейросетевые уровни длинных нард скрыты.");
                    DesktopLog.ModelLoadFailed(log, loadedLong.Error);
                }
            }
            else
            {
                output.WriteLine("Модель длинных нард не найдена (models/long.onnx): нейросетевые уровни длинных нард скрыты.");
            }
        }
        catch (Exception ex)
        {
            // Родная библиотека ONNX Runtime может не загрузиться на конкретной системе; это не повод ронять игру.
            output.WriteLine("Не удалось загрузить ONNX Runtime: нейросетевые уровни скрыты.");
            DesktopLog.ModelRuntimeFailed(log, ex);
            return EmptyProvider();
        }

        return evaluators.Count == 0 ? EmptyProvider() : new EvaluatorProvider(evaluators);
    }

    private static byte[]? ReadIfExists(string path) => File.Exists(path) ? File.ReadAllBytes(path) : null;

    private static EvaluatorProvider EmptyProvider() => new(new Dictionary<NardyVariant, IPositionEvaluator>());
}
