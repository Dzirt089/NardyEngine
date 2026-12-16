using System.Reflection;

namespace Nardy.Core;

/// <summary>
/// Базовый класс «умных перечислений» вместо <c>enum</c> (AGENTS.md §2): значение несёт идентификатор, имя и поведение.
/// </summary>
public abstract class Enumeration : IEquatable<Enumeration>, IComparable<Enumeration>
{
    /// <summary>Создаёт значение перечисления.</summary>
    /// <param name="id">Числовой идентификатор, уникальный в пределах типа.</param>
    /// <param name="name">Имя значения.</param>
    protected Enumeration(int id, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Id = id;
        Name = name;
    }

    /// <summary>Числовой идентификатор.</summary>
    public int Id { get; }

    /// <summary>Имя значения.</summary>
    public string Name { get; }

    /// <summary>Возвращает все значения типа, объявленные как публичные статические поля.</summary>
    /// <typeparam name="T">Тип перечисления.</typeparam>
    /// <returns>Неизменяемый список значений.</returns>
    public static IReadOnlyList<T> GetAll<T>()
        where T : Enumeration
    {
        // Рефлексия по полям избавляет от ручного списка, который легко забыть обновить при добавлении значения.
        return typeof(T)
            .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(field => field.FieldType == typeof(T))
            .Select(field => (T)field.GetValue(null)!)
            .ToList()
            .AsReadOnly();
    }

    /// <summary>Ищет значение по идентификатору.</summary>
    /// <typeparam name="T">Тип перечисления.</typeparam>
    /// <param name="id">Идентификатор.</param>
    /// <returns>Значение или отказ, если такого идентификатора нет.</returns>
    public static Result<T> FromId<T>(int id)
        where T : Enumeration
    {
        foreach (var item in GetAll<T>())
        {
            if (item.Id == id)
            {
                return Result<T>.Ok(item);
            }
        }

        return Result<T>.Fail($"Значение с идентификатором {id} не найдено в {typeof(T).Name}.");
    }

    /// <summary>Ищет значение по имени без учёта регистра.</summary>
    /// <typeparam name="T">Тип перечисления.</typeparam>
    /// <param name="name">Имя.</param>
    /// <returns>Значение или отказ, если такого имени нет.</returns>
    public static Result<T> FromName<T>(string name)
        where T : Enumeration
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result<T>.Fail($"Имя значения {typeof(T).Name} не задано.");
        }

        foreach (var item in GetAll<T>())
        {
            if (string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return Result<T>.Ok(item);
            }
        }

        return Result<T>.Fail($"Значение «{name}» не найдено в {typeof(T).Name}.");
    }

    /// <inheritdoc />
    public bool Equals(Enumeration? other) =>
        other is not null && GetType() == other.GetType() && Id == other.Id;

    /// <inheritdoc />
    public override bool Equals(object? obj) => Equals(obj as Enumeration);

    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(GetType(), Id);

    /// <inheritdoc />
    public int CompareTo(Enumeration? other) => other is null ? 1 : Id.CompareTo(other.Id);

    /// <inheritdoc />
    public override string ToString() => Name;

    /// <summary>Равенство по типу и идентификатору.</summary>
    /// <param name="left">Левый операнд.</param>
    /// <param name="right">Правый операнд.</param>
    /// <returns><see langword="true"/>, если значения равны.</returns>
    public static bool operator ==(Enumeration? left, Enumeration? right) =>
        left is null ? right is null : left.Equals(right);

    /// <summary>Неравенство по типу и идентификатору.</summary>
    /// <param name="left">Левый операнд.</param>
    /// <param name="right">Правый операнд.</param>
    /// <returns><see langword="true"/>, если значения различаются.</returns>
    public static bool operator !=(Enumeration? left, Enumeration? right) => !(left == right);
}
