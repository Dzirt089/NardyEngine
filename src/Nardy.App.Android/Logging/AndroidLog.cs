using Avalonia;
using Avalonia.Android;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Nardy.AI.Onnx;
using Nardy.App.Services;
using Nardy.App.ViewModels;

namespace Nardy.App.Android;

/// <summary>Сообщения журнала Android-головы (только <c>[LoggerMessage]</c>, AGENTS.md §7).</summary>
internal static partial class AndroidLog
{
    [LoggerMessage(EventId = 101, Level = LogLevel.Information, Message = "Модель коротких нард загружена из ассетов APK: {Files}.")]
    public static partial void ModelLoaded(ILogger logger, string files);

    [LoggerMessage(EventId = 102, Level = LogLevel.Warning, Message = "Модель коротких нард не загружена: {Reason}. Нейросетевые уровни скрыты.")]
    public static partial void ModelLoadFailed(ILogger logger, string reason);

    [LoggerMessage(EventId = 103, Level = LogLevel.Error, Message = "Не удалось загрузить ONNX Runtime: {Reason}. Нейросетевые уровни скрыты.")]
    public static partial void RuntimeFailed(ILogger logger, string reason);

    [LoggerMessage(EventId = 104, Level = LogLevel.Warning, Message = "Сигнал {Cue} не подан: {Reason}.")]
    public static partial void FeedbackFailed(ILogger logger, string cue, string reason);
}
