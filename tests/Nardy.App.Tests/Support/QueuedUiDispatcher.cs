using Nardy.App.Services;

namespace Nardy.App.Tests.Support;

/// <summary>Диспетчер тестов: хранит опубликованные действия и выполняет их, только когда тест разрешит. Моделирует UI-поток без окна.</summary>
internal sealed class QueuedUiDispatcher : IUiDispatcher
{
    private readonly Queue<Action> _queue = new();
    private readonly object _gate = new();
    private TaskCompletionSource _arrived = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <inheritdoc />
    public void Post(Action action)
    {
        lock (_gate)
        {
            _queue.Enqueue(action);
            _arrived.TrySetResult();
        }
    }

    /// <summary>Ждёт публикации действия фоновым потоком.</summary>
    /// <param name="timeout">Предел ожидания.</param>
    /// <returns><see langword="true"/>, если действие пришло.</returns>
    public async Task<bool> WaitForPostAsync(TimeSpan timeout)
    {
        Task arrived;
        lock (_gate)
        {
            arrived = _arrived.Task;
        }

        return await Task.WhenAny(arrived, Task.Delay(timeout)) == arrived;
    }

    /// <summary>Выполняет все опубликованные действия на вызывающем потоке.</summary>
    public void RunAll()
    {
        while (true)
        {
            Action action;
            lock (_gate)
            {
                if (_queue.Count == 0)
                {
                    _arrived = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                    return;
                }

                action = _queue.Dequeue();
            }

            action();
        }
    }
}
