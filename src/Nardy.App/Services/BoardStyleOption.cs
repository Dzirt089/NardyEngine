namespace Nardy.App.Services;

/// <summary>Пункт списка «Доска».</summary>
/// <param name="Style">Отделка.</param>
/// <param name="Title">Подпись.</param>
public sealed record BoardStyleOption(BoardStyle Style, string Title);
