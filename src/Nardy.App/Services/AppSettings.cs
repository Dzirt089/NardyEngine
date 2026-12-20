namespace Nardy.App.Services;

/// <summary>
/// Сохраняемые настройки (D-011). Значения хранятся именами `Enumeration`: файл остаётся читаемым и переживает перенумерацию.
/// Любое поле может отсутствовать или быть неизвестным — модель представления подставит значение по умолчанию.
/// </summary>
/// <param name="Variant">Имя варианта нард.</param>
/// <param name="Level">Имя уровня сложности.</param>
/// <param name="HumanColor">Имя цвета человека.</param>
/// <param name="Theme">Имя темы оформления.</param>
public sealed record AppSettings(string? Variant, string? Level, string? HumanColor, string? Theme)
{
    /// <summary>
    /// Уменьшить анимации: бросок и полёты показываются сразу. Свойство, а не параметр конструктора, — так старые
    /// файлы без этого поля читаются со значением <see langword="false"/> (спека 15, §7).
    /// </summary>
    public bool ReduceMotion { get; init; }

    /// <summary>
    /// Бросать кубики вручную. По умолчанию <see langword="false"/>: кубики бросаются сами в начале хода (спека 17, §3.3);
    /// старые файлы без поля читаются как автобросок.
    /// </summary>
    public bool ManualRoll { get; init; }

    /// <summary>
    /// Не разыгрывать первый ход: партию всегда начинают Белые. По умолчанию <see langword="false"/> — каждый бросает
    /// одну кость, больше — ходит первым (D-023); старые файлы без поля читаются как розыгрыш.
    /// </summary>
    public bool SkipOpeningRoll { get; init; }

    /// <summary>Имя отделки доски (<see cref="Services.BoardStyle"/>); нет поля — дерево (спека 20).</summary>
    public string? BoardStyle { get; init; }

    /// <summary>Имя скорости анимаций (<see cref="Services.AnimationSpeed"/>); нет поля — обычная.</summary>
    public string? AnimationSpeed { get; init; }

    /// <summary>Скрыть номера пунктов; по умолчанию номера видны.</summary>
    public bool HidePointNumbers { get; init; }

    /// <summary>
    /// Не показывать стрелки хода соперника; по умолчанию стрелки показаны (этап 27).
    /// Старые файлы без поля читаются как <see langword="false"/>.
    /// </summary>
    public bool HideOpponentArrows { get; init; }

    /// <summary>Выключить звук; по умолчанию звук включён.</summary>
    public bool Mute { get; init; }

    /// <summary>Выключить вибрацию; по умолчанию вибрация включена.</summary>
    public bool NoVibration { get; init; }

    /// <summary>
    /// Обучение при первом запуске уже показано (спека 22, §8). По умолчанию <see langword="false"/>:
    /// старые файлы без поля читаются как «обучение не показывалось».
    /// </summary>
    public bool TutorialSeen { get; init; }

    /// <summary>Настройки по умолчанию: короткие нарды, 10 кю, человек играет Белыми, светлая тема.</summary>
    public static AppSettings Default { get; } = new(
        NardyVariant.Short.Name,
        DifficultyLevel.Intermediate.Name,
        PlayerColor.White.Name,
        AppTheme.Light.Name);
}
