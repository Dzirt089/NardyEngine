namespace Nardy.App.Services;

/// <summary>Итог против одного уровня: побед из сыгранных партий.</summary>
/// <param name="Wins">Число побед.</param>
/// <param name="Games">Число партий.</param>
public readonly record struct LevelTally(int Wins, int Games);
