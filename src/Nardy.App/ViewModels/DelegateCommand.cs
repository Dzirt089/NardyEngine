using System.Windows.Input;

namespace Nardy.App.ViewModels;

/// <summary>Команда, вызывающая делегат; доступность вычисляется делегатом и обновляется вызовом <see cref="RaiseCanExecuteChanged"/>.</summary>
public sealed class DelegateCommand : ICommand
{
    private readonly Action<object?> _execute;
    private readonly Func<object?, bool>? _canExecute;

    /// <summary>Создаёт команду.</summary>
    /// <param name="execute">Выполняемое действие.</param>
    /// <param name="canExecute">Условие доступности; <see langword="null"/> — всегда доступна.</param>
    public DelegateCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
    {
        ArgumentNullException.ThrowIfNull(execute);
        _execute = execute;
        _canExecute = canExecute;
    }

    /// <inheritdoc />
    public event EventHandler? CanExecuteChanged;

    /// <inheritdoc />
    public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter) ?? true;

    /// <inheritdoc />
    public void Execute(object? parameter) => _execute(parameter);

    /// <summary>Сообщает, что доступность команды могла измениться.</summary>
    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
