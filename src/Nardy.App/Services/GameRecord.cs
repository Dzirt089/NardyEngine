namespace Nardy.App.Services;

/// <summary>Запись о сыгранной партии для истории и итогов по уровням (спека 19).</summary>
/// <param name="FinishedAt">Момент окончания (UTC, из <see cref="TimeProvider"/>).</param>
/// <param name="Variant">Имя варианта (<see cref="NardyVariant"/>.Name) — ключ для подсчёта.</param>
/// <param name="VariantTitle">Название варианта для показа.</param>
/// <param name="Level">Имя уровня (<see cref="DifficultyLevel"/>.Name) — ключ для подсчёта.</param>
/// <param name="LevelTitle">Название уровня для показа.</param>
/// <param name="Won">Победил ли человек.</param>
/// <param name="Moves">Сыграно шагов за партию.</param>
/// <param name="Mistakes">Ошибок по оценке наставника.</param>
/// <param name="Inaccuracies">Неточностей по оценке наставника.</param>
/// <param name="HumanDicePips">Сумма очков на кубиках человека.</param>
/// <param name="OpponentDicePips">Сумма очков на кубиках соперника.</param>
public sealed record GameRecord(
    DateTimeOffset FinishedAt,
    string Variant,
    string VariantTitle,
    string Level,
    string LevelTitle,
    bool Won,
    int Moves,
    int Mistakes,
    int Inaccuracies,
    int HumanDicePips,
    int OpponentDicePips);
