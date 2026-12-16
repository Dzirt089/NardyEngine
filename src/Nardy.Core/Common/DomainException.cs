namespace Nardy.Core;

/// <summary>
/// Нарушение инварианта движка (рассинхрон состояния, точка вне доски, ход не задан).
/// Ожидаемые отказы (нелегальный ход, «заперт») этим исключением не сообщаются — для них есть <see cref="Result"/>.
/// </summary>
public sealed class DomainException : Exception
{
    /// <summary>Создаёт исключение с сообщением на русском языке.</summary>
    /// <param name="message">Описание нарушенного инварианта.</param>
    public DomainException(string message)
        : base(message)
    {
    }

    /// <summary>Создаёт исключение с сообщением и внутренней причиной.</summary>
    /// <param name="message">Описание нарушенного инварианта.</param>
    /// <param name="innerException">Исходная причина.</param>
    public DomainException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
