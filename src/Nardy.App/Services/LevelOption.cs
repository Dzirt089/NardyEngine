namespace Nardy.App.Services;

/// <summary>Уровень сложности для списка выбора: сам уровень и подпись «N кю» / «N дан».</summary>
/// <param name="Level">Уровень сложности.</param>
/// <param name="Label">Подпись для интерфейса.</param>
public sealed record LevelOption(DifficultyLevel Level, string Label);
