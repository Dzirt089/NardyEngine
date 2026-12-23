using System.Text.RegularExpressions;
using Nardy.App.Controls;
using SkiaSharp;

namespace Nardy.App.Tests;

/// <summary>Проверка доступности (спека 22, §7): имена и тексты интерактивных контролов, контраст WCAG AA.</summary>
public sealed class AccessibilityTests
{
    private const double MinContrast = 4.5;

    private static readonly string[] Screens =
    {
        "src/Nardy.App/Views/GameScreen.axaml",
        "src/Nardy.App/Views/HomeView.axaml",
        "src/Nardy.App/Views/LobbyView.axaml",
        "src/Nardy.App/Views/MenuView.axaml",
        "src/Nardy.App/Views/AboutView.axaml",
        "src/Nardy.App/Views/SettingsSheet.axaml",
        "src/Nardy.App/Views/DetailsSheet.axaml",
        "src/Nardy.App/Views/MainWindow.axaml",
    };

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "NardyEngine.sln")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return directory.FullName;
    }

    private static string RepoFile(string relativePath) => File.ReadAllText(Path.Combine(RepoRoot(), relativePath));

    [Fact]
    public void Интерактивные_контролы_имеют_имя_или_текст()
    {
        var problems = new List<string>();
        foreach (var path in Screens)
        {
            var xaml = RepoFile(path);
            foreach (Match match in Regex.Matches(xaml, "<(Button|CheckBox|ComboBox)(?=\\s|/?>)[^>]*>", RegexOptions.Singleline))
            {
                var tag = match.Value;
                var hasName = Regex.IsMatch(tag, "AutomationProperties\\.Name=\"[^\"]+\"");
                var hasText = Regex.IsMatch(tag, "Content=\"[^{][^\"]*\"");
                if (!hasName && (match.Groups[1].Value == "ComboBox" || !hasText))
                {
                    problems.Add($"{path}: {tag.Split('\n')[0].Trim()}");
                }
            }
        }

        Assert.True(problems.Count == 0, string.Join("; ", problems));
    }

    [Fact]
    public void Доска_арены_имеет_доступное_имя()
    {
        Assert.Contains("AutomationProperties.Name=\"Доска\"", RepoFile("src/Nardy.App/Views/GameScreen.axaml"));
    }

    [Fact]
    public void Контраст_текста_не_ниже_AA()
    {
        var pairs = new (string Name, Func<BoardPalette, SKColor> Text, Func<BoardPalette, SKColor> Background)[]
        {
            ("основной текст на фоне окна", palette => palette.PrimaryText, palette => palette.WindowBackground),
            ("второстепенный текст на фоне окна", palette => palette.MutedText, palette => palette.WindowBackground),
            ("текст на акценте", palette => palette.AccentText, palette => palette.Accent),
        };
        var failures = new List<string>();
        foreach (var (themeName, palette) in new[] { ("светлая", BoardPalette.Light), ("тёмная", BoardPalette.Dark) })
        {
            foreach (var (name, text, background) in pairs)
            {
                var ratio = Contrast(text(palette), background(palette));
                if (ratio < MinContrast)
                {
                    failures.Add($"{themeName}: {name} = {ratio:0.00}");
                }
            }
        }

        Assert.True(failures.Count == 0, string.Join("; ", failures));
    }

    private static double Contrast(SKColor first, SKColor second)
    {
        var light = Math.Max(Luminance(first), Luminance(second));
        var dark = Math.Min(Luminance(first), Luminance(second));
        return (light + 0.05) / (dark + 0.05);
    }

    private static double Luminance(SKColor color) =>
        (0.2126 * Channel(color.Red)) + (0.7152 * Channel(color.Green)) + (0.0722 * Channel(color.Blue));

    private static double Channel(byte value)
    {
        var normalized = value / 255.0;
        return normalized <= 0.03928 ? normalized / 12.92 : Math.Pow((normalized + 0.055) / 1.055, 2.4);
    }
}
