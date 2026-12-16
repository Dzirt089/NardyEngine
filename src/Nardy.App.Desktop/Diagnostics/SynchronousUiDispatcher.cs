using Nardy.App.Services;

namespace Nardy.App.Desktop.Diagnostics;

/// <summary>Диспетчер проверочных режимов без окна: выполняет действие на вызывающем потоке.</summary>
internal sealed class SynchronousUiDispatcher : IUiDispatcher
{
    /// <inheritdoc />
    public void Post(Action action) => action();
}
