namespace Nardy.Core;

/// <summary>
/// Итог операции без значения: успех или ожидаемый отказ с текстом причины на русском.
/// </summary>
/// <remarks>
/// <c>default(Result)</c> считается неуспехом: так забытая инициализация не маскируется под удачу.
/// </remarks>
public readonly struct Result
{
    private const string UninitializedMessage = "Результат не инициализирован.";

    private readonly bool _isSuccess;
    private readonly string? _error;

    private Result(bool isSuccess, string? error)
    {
        _isSuccess = isSuccess;
        _error = error;
    }

    /// <summary>Признак успеха.</summary>
    public bool IsSuccess => _isSuccess;

    /// <summary>Признак отказа.</summary>
    public bool IsFailure => !_isSuccess;

    /// <summary>Причина отказа, пригодная для показа пользователю; для успеха — пустая строка.</summary>
    public string Error => _isSuccess ? string.Empty : _error ?? UninitializedMessage;

    /// <summary>Успешный результат.</summary>
    /// <returns>Результат без ошибки.</returns>
    public static Result Ok() => new(true, null);

    /// <summary>Отказ с причиной.</summary>
    /// <param name="error">Текст причины на русском языке.</param>
    /// <returns>Результат с ошибкой.</returns>
    public static Result Fail(string error)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(error);
        return new Result(false, error);
    }
}

/// <summary>
/// Итог операции со значением: успех со значением или ожидаемый отказ с текстом причины на русском.
/// </summary>
/// <typeparam name="T">Тип значения успешного результата.</typeparam>
/// <remarks>
/// <c>default(Result&lt;T&gt;)</c> считается неуспехом.
/// </remarks>
public readonly struct Result<T>
{
    private const string UninitializedMessage = "Результат не инициализирован.";

    private readonly bool _isSuccess;
    private readonly T? _value;
    private readonly string? _error;

    private Result(bool isSuccess, T? value, string? error)
    {
        _isSuccess = isSuccess;
        _value = value;
        _error = error;
    }

    /// <summary>Признак успеха.</summary>
    public bool IsSuccess => _isSuccess;

    /// <summary>Признак отказа.</summary>
    public bool IsFailure => !_isSuccess;

    /// <summary>Причина отказа; для успеха — пустая строка.</summary>
    public string Error => _isSuccess ? string.Empty : _error ?? UninitializedMessage;

    /// <summary>
    /// Значение успешного результата. Обращение к значению отказа — нарушение инварианта вызывающего кода.
    /// </summary>
    /// <exception cref="DomainException">Результат — отказ.</exception>
    public T Value => _isSuccess
        ? _value!
        : throw new DomainException("Нельзя получить значение неуспешного результата: " + Error);

    /// <summary>Успешный результат со значением.</summary>
    /// <param name="value">Значение.</param>
    /// <returns>Успешный результат.</returns>
    public static Result<T> Ok(T value) => new(true, value, null);

    /// <summary>Отказ с причиной.</summary>
    /// <param name="error">Текст причины на русском языке.</param>
    /// <returns>Результат с ошибкой.</returns>
    public static Result<T> Fail(string error)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(error);
        return new Result<T>(false, default, error);
    }
}
