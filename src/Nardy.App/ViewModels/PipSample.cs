namespace Nardy.App.ViewModels;

/// <summary>Точка графика пипсов: сколько осталось пройти человеку и сопернику после очередного хода.</summary>
/// <param name="Human">Пипсы человека.</param>
/// <param name="Opponent">Пипсы соперника.</param>
public readonly record struct PipSample(int Human, int Opponent);
