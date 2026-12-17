using Microsoft.Extensions.Logging;
using Nardy.AI;
using Nardy.AI.Onnx;
using Nardy.App.Services;
using Nardy.Core;

namespace Nardy.App.Android.Services;

/// <summary>Оценщики для Android-головы: модели читаются из ассетов APK (<c>Models/*.onnx</c>) и разбираются через <see cref="Nardy.AI.Onnx.OnnxShortModelLoader"/>.</summary>
internal static class AndroidEvaluatorSetup
{
    private const string ModelsAssetFolder = "Models";
    private const string ContactFile = "short-wildbg-contact.onnx";
    private const string RaceFile = "short-wildbg-race.onnx";
    private const string UnifiedFile = "short-wildbg.onnx";
    private const string LegacyFile = "short.onnx";

    /// <summary>Собирает источник оценщиков из ассетов; при любой ошибке возвращает пустой источник, а не роняет игру.</summary>
    /// <param name="openAsset">Открывает ассет по имени (в приложении — <c>Android.Content.Res.AssetManager.Open</c>).</param>
    /// <param name="logger">Журнал.</param>
    /// <returns>Источник оценщиков для App.</returns>
    public static IEvaluatorProvider Create(Func<string, Stream?> openAsset, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(openAsset);
        ArgumentNullException.ThrowIfNull(logger);
        try
        {
            var contact = Read(openAsset, ContactFile);
            var race = Read(openAsset, RaceFile);
            var unified = Read(openAsset, UnifiedFile);
            var legacy = Read(openAsset, LegacyFile);
            var loaded = EvaluatorCatalog.Build(new OnnxShortModelLoader(), contact, race, unified, legacy);
            if (loaded.IsSuccess)
            {
                var files = string.Join(", ", new[] { (ContactFile, contact), (RaceFile, race), (UnifiedFile, unified), (LegacyFile, legacy) }
                    .Where(item => item.Item2 is not null)
                    .Select(item => item.Item1));
                AndroidLog.ModelLoaded(logger, files);
                return loaded.Value;
            }

            AndroidLog.ModelLoadFailed(logger, loaded.Error);
        }
        catch (Exception ex)
        {
            // Родная библиотека ONNX Runtime может не загрузиться на конкретном устройстве; игра должна работать на 30–10 кю.
            AndroidLog.RuntimeFailed(logger, ex.Message);
        }

        return new EvaluatorProvider(new Dictionary<NardyVariant, IPositionEvaluator>());
    }

    private static byte[]? Read(Func<string, Stream?> openAsset, string file)
    {
        using var stream = openAsset($"{ModelsAssetFolder}/{file}");
        if (stream is null)
        {
            return null;
        }

        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.Length == 0 ? null : memory.ToArray();
    }
}
