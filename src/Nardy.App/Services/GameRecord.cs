namespace Nardy.App.Services;

/// <summary>Режимы партий для статистики.</summary>
public static class GameModes
{
    /// <summary>Партия с ИИ.</summary>
    public const string Ai = "ai";

    /// <summary>Локальная партия с другом (hot-seat).</summary>
    public const string Friend = "friend";

    /// <summary>Партия с другом по Wi-Fi.</summary>
    public const string Network = "network";

    /// <summary>Название режима для показа.</summary>
    /// <param name="mode">Имя режима.</param>
    /// <returns>Название.</returns>
    public static string Title(string? mode) => mode switch
    {
        Friend => "С другом",
        Network => "По Wi-Fi",
        _ => "С ИИ",
    };
}

/// <summary>Точка истории пипсов партии для графика последней партии в статистике (спека 39).</summary>
/// <param name="Human">Пипсы человека (в партии с другом — Белых).</param>
/// <param name="Opponent">Пипсы соперника (в партии с другом — Чёрных).</param>
public sealed record GamePipPoint(int Human, int Opponent);

/// <summary>Запись о сыгранной партии для истории и статистики (спека 19, 37).</summary>
/// <param name="FinishedAt">Момент окончания (UTC, из <see cref="TimeProvider"/>).</param>
/// <param name="Variant">Имя варианта (<see cref="NardyVariant"/>.Name) — ключ для подсчёта.</param>
/// <param name="VariantTitle">Название варианта для показа.</param>
/// <param name="Level">Имя уровня (<see cref="DifficultyLevel"/>.Name) — ключ для подсчёта; пусто вне ИИ.</param>
/// <param name="LevelTitle">Название уровня для показа; пусто вне ИИ.</param>
/// <param name="Won">Победил ли человек (в партии с другом — Белые).</param>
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
    int OpponentDicePips)
{
    /// <summary>Режим партии (<see cref="GameModes"/>); старые записи считаются партиями с ИИ.</summary>
    public string Mode { get; init; } = GameModes.Ai;

    /// <summary>Цвет человека (White/Black); пусто у старых записей — считается White.</summary>
    public string? HumanColor { get; init; }

    /// <summary>Цвет победителя (White/Black); пусто у старых записей.</summary>
    public string? WinnerColor { get; init; }

    /// <summary>Длительность партии в секундах.</summary>
    public int DurationSeconds { get; init; }

    /// <summary>Сколько шашек сбил человек.</summary>
    public int HitsHuman { get; init; }

    /// <summary>Сколько шашек сбил соперник.</summary>
    public int HitsOpponent { get; init; }

    /// <summary>Сколько раз бросал кубики человек.</summary>
    public int RollsHuman { get; init; }

    /// <summary>Сколько раз бросал кубики соперник.</summary>
    public int RollsOpponent { get; init; }

    /// <summary>Сколько дублей выпало человеку.</summary>
    public int DoublesHuman { get; init; }

    /// <summary>Сколько дублей выпало сопернику.</summary>
    public int DoublesOpponent { get; init; }

    /// <summary>Сколько подсказок использовано.</summary>
    public int HintsUsed { get; init; }

    /// <summary>История пипсов партии после каждого хода; <see langword="null"/> у старых записей и партий без точек.</summary>
    public GamePipPoint[]? PipHistory { get; init; }
}
