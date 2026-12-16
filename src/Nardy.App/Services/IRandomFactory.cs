namespace Nardy.App.Services;

/// <summary>Создаёт генераторы случайных чисел для партии; в тестах возвращает генераторы с фиксированным seed (backend.md §7).</summary>
public interface IRandomFactory
{
    /// <summary>Создаёт новый генератор.</summary>
    /// <returns>Генератор случайных чисел.</returns>
    Random Create();
}
