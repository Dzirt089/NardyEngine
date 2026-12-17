using SkiaSharp;

namespace Nardy.App.Controls;

/// <summary>Цвета доски и интерфейса для светлой и тёмной темы. Единственный источник цветов: рисует доску <see cref="BoardPainter"/>, кисти окон и панелей строит <see cref="ThemeBrushes"/>.</summary>
/// <param name="Background">Фон доски; совпадает с фоном окна, чтобы доска не выделялась прямоугольником.</param>
/// <param name="Field">Игровое поле.</param>
/// <param name="DarkTriangle">Тёмные пункты.</param>
/// <param name="LightTriangle">Светлые пункты.</param>
/// <param name="Bar">Бар.</param>
/// <param name="Tray">Лоток дома.</param>
/// <param name="WhiteChecker">Белая шашка.</param>
/// <param name="BlackChecker">Чёрная шашка.</param>
/// <param name="CheckerOutline">Контур шашки.</param>
/// <param name="Label">Подписи (номера пунктов, счётчики на лотке).</param>
/// <param name="Selected">Выбранная шашка и пункт.</param>
/// <param name="Target">Пункты, куда можно сходить.</param>
/// <param name="LastMove">Пункты последнего хода.</param>
/// <param name="DieFace">Грань кубика.</param>
/// <param name="DiePip">Точка на кубике.</param>
/// <param name="DieOutline">Контур кубика.</param>
/// <param name="WindowBackground">Фон окна и доски вокруг поля.</param>
/// <param name="PanelBackground">Фон панели управления.</param>
/// <param name="PanelBorder">Рамка панели управления.</param>
/// <param name="PrimaryText">Основной текст интерфейса.</param>
/// <param name="MutedText">Второстепенный текст интерфейса.</param>
/// <param name="Accent">Акцент: главная кнопка и индикатор хода ИИ.</param>
/// <param name="AccentText">Текст на акцентном фоне.</param>
public sealed record BoardPalette(
    SKColor Background,
    SKColor Field,
    SKColor DarkTriangle,
    SKColor LightTriangle,
    SKColor Bar,
    SKColor Tray,
    SKColor WhiteChecker,
    SKColor BlackChecker,
    SKColor CheckerOutline,
    SKColor Label,
    SKColor Selected,
    SKColor Target,
    SKColor LastMove,
    SKColor DieFace,
    SKColor DiePip,
    SKColor DieOutline,
    SKColor WindowBackground,
    SKColor PanelBackground,
    SKColor PanelBorder,
    SKColor PrimaryText,
    SKColor MutedText,
    SKColor Accent,
    SKColor AccentText)
{
    /// <summary>Светлая тема: тёплый светлый фон окна, песочное поле доски, зелёный акцент.</summary>
    public static BoardPalette Light { get; } = new(
        new SKColor(0xF5, 0xEF, 0xE3),
        new SKColor(0xD9, 0xBF, 0x8C),
        new SKColor(0x8B, 0x4A, 0x2B),
        new SKColor(0xE9, 0xD8, 0xB0),
        new SKColor(0x5A, 0x3E, 0x2A),
        new SKColor(0x6B, 0x4E, 0x36),
        new SKColor(0xF6, 0xF1, 0xE3),
        new SKColor(0x26, 0x26, 0x2B),
        new SKColor(0x20, 0x20, 0x20),
        new SKColor(0x4A, 0x3E, 0x30),
        new SKColor(0xFF, 0xD5, 0x2E),
        new SKColor(0x2E, 0xC4, 0x5A),
        new SKColor(0x3D, 0x8B, 0xFF),
        new SKColor(0xFA, 0xFA, 0xF5),
        new SKColor(0x1B, 0x1B, 0x1F),
        new SKColor(0x20, 0x20, 0x20),
        new SKColor(0xF5, 0xEF, 0xE3),
        new SKColor(0xFF, 0xFF, 0xFF),
        new SKColor(0xD8, 0xCD, 0xBB),
        new SKColor(0x1F, 0x1B, 0x16),
        new SKColor(0x5E, 0x56, 0x48),
        new SKColor(0x1B, 0x5E, 0x20),
        new SKColor(0xFF, 0xFF, 0xFF));

    /// <summary>Тёмная тема: графит, холодное поле доски, светлый контур у шашек и зелёный акцент.</summary>
    public static BoardPalette Dark { get; } = new(
        new SKColor(0x15, 0x17, 0x1C),
        new SKColor(0x2B, 0x33, 0x45),
        new SKColor(0x5B, 0x6B, 0x8C),
        new SKColor(0x3E, 0x4A, 0x66),
        new SKColor(0x1D, 0x22, 0x2E),
        new SKColor(0x23, 0x29, 0x38),
        new SKColor(0xF1, 0xF1, 0xEC),
        new SKColor(0x0C, 0x0C, 0x10),
        new SKColor(0xB4, 0xBE, 0xD2),
        new SKColor(0xD5, 0xDC, 0xEA),
        new SKColor(0xFF, 0xD5, 0x2E),
        new SKColor(0x3E, 0xD9, 0x73),
        new SKColor(0x58, 0xA6, 0xFF),
        new SKColor(0xF4, 0xF4, 0xEE),
        new SKColor(0x1B, 0x1B, 0x1F),
        new SKColor(0xB4, 0xBE, 0xD2),
        new SKColor(0x15, 0x17, 0x1C),
        new SKColor(0x1E, 0x22, 0x2B),
        new SKColor(0x34, 0x3B, 0x4A),
        new SKColor(0xEC, 0xEF, 0xF4),
        new SKColor(0xA7, 0xB0, 0xC0),
        new SKColor(0x66, 0xBB, 0x6A),
        new SKColor(0x08, 0x13, 0x0A));

    /// <summary>Палитра для темы.</summary>
    /// <param name="dark">Тема тёмная.</param>
    /// <returns>Светлая или тёмная палитра.</returns>
    public static BoardPalette For(bool dark) => dark ? Dark : Light;
}
