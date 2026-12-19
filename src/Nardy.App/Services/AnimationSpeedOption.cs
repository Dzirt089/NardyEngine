namespace Nardy.App.Services;

/// <summary>Пункт списка «Скорость анимаций».</summary>
/// <param name="Speed">Скорость.</param>
/// <param name="Title">Подпись.</param>
public sealed record AnimationSpeedOption(AnimationSpeed Speed, string Title);
