namespace Nardy.App.Services;

/// <summary>Создаёт генераторы случайных чисел для партии; в тестах возвращает генераторы с фиксированным seed (backend.md §7).</summary>
public interface IRandomFactory
{
    /// <summary>Создаёт новый генератор (для ИИ).</summary>
    /// <returns>Генератор случайных чисел.</returns>
    Random Create();

    /// <summary>Создаёт генератор кубиков, отдельный от генератора ИИ (спека 17, §3.4). По умолчанию — как <see cref="Create"/>.</summary>
    /// <returns>Генератор кубиков.</returns>
    Random CreateDice() => Create();
}
