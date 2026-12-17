namespace Nardy.App.Services;

/// <summary>Уровень сложности для списка выбора: сам уровень и подпись «разряд (ориентир) / описание».</summary>
/// <param name="Level">Уровень сложности.</param>
/// <param name="Label">Подпись для интерфейса, например «III разряд / Начинающий».</param>
public sealed record LevelOption(DifficultyLevel Level, string Label);
