namespace Nardy.App.Services;

/// <summary>Публикация результата на UI-поток. В приложении — Dispatcher.UIThread.Post; в тестах — управляемая очередь (backend.md §6).</summary>
public interface IUiDispatcher
{
    /// <summary>Ставит действие в очередь UI-потока и сразу возвращает управление.</summary>
    /// <param name="action">Действие.</param>
    void Post(Action action);
}
