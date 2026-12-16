namespace Nardy.Core;

/// <summary>
/// Значение-заглушка для <see cref="Result{T}"/>, когда у успешной операции нет полезного результата.
/// </summary>
public readonly record struct Unit
{
    /// <summary>Единственное значение типа.</summary>
    public static Unit Value => default;
}
