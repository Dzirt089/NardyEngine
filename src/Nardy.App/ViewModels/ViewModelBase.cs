using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Nardy.App.ViewModels;

/// <summary>Основа моделей представления: <see cref="INotifyPropertyChanged"/> вручную (CommunityToolkit.Mvvm не используется, D-009).</summary>
public abstract class ViewModelBase : INotifyPropertyChanged
{
    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Записывает значение поля и уведомляет об изменении, если оно изменилось.</summary>
    /// <typeparam name="T">Тип свойства.</typeparam>
    /// <param name="field">Поле хранения.</param>
    /// <param name="value">Новое значение.</param>
    /// <param name="propertyName">Имя свойства (подставляется компилятором).</param>
    /// <returns><see langword="true"/>, если значение изменилось.</returns>
    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    /// <summary>Сообщает об изменении свойства.</summary>
    /// <param name="propertyName">Имя свойства.</param>
    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
