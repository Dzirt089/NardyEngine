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

    /// <summary>Настройки по умолчанию: короткие нарды, 10 кю, человек играет Белыми, светлая тема.</summary>
    public static AppSettings Default { get; } = new(
        NardyVariant.Short.Name,
        DifficultyLevel.Intermediate.Name,
        PlayerColor.White.Name,
        AppTheme.Light.Name);
}
