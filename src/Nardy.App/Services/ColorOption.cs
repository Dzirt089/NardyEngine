namespace Nardy.App.Services;

/// <summary>Цвет человека для списка выбора: сам цвет и подпись.</summary>
/// <param name="Color">Цвет игрока.</param>
/// <param name="Title">Подпись для интерфейса.</param>
public sealed record ColorOption(PlayerColor Color, string Title);
