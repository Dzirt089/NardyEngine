using Avalonia.Threading;

namespace Nardy.App.Services;

/// <summary>Публикация на UI-поток Avalonia через <c>Dispatcher.UIThread.Post</c>.</summary>
public sealed class AvaloniaUiDispatcher : IUiDispatcher
{
    /// <inheritdoc />
    public void Post(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        Dispatcher.UIThread.Post(action);
    }
}
