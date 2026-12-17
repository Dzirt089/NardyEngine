namespace Nardy.App.Tests;

/// <summary>Проверки разметки вида партии по исходникам (без запуска Avalonia): единый фон, индикатор ИИ, крупная кнопка, адаптивная раскладка.</summary>
public sealed class LayoutTests
{
    private static string ReadRepoFile(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "NardyEngine.sln")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return File.ReadAllText(Path.Combine(directory.FullName, relativePath));
    }

    [Fact]
    public void Вид_партии_красит_фон_кистью_из_палитры()
    {
        var view = ReadRepoFile("src/Nardy.App/Views/GameScreen.axaml");

        Assert.Contains("Background=\"{DynamicResource AppWindowBackgroundBrush}\"", view);
    }

    [Fact]
    public void Вид_партии_показывает_индикатор_хода_ИИ()
    {
        var view = ReadRepoFile("src/Nardy.App/Views/GameScreen.axaml");

        Assert.Contains("<ProgressBar", view);
        Assert.Contains("IsVisible=\"{Binding IsAiThinking}\"", view);
    }

    [Fact]
    public void Кнопка_броска_кубиков_акцентная_и_крупная()
    {
        var view = ReadRepoFile("src/Nardy.App/Views/GameScreen.axaml");

        Assert.Contains("Command=\"{Binding RollCommand}\" Classes=\"primary\"", view);
        Assert.Contains("Height=\"52\"", view);
    }

    [Fact]
    public void Вид_партии_переключает_раскладку_по_ширине()
    {
        var code = ReadRepoFile("src/Nardy.App/Views/GameScreen.axaml.cs");

        Assert.Contains("WideMinWidth", code);
        Assert.Contains("ColumnDefinitions", code);
        Assert.Contains("RowDefinitions", code);
    }
}
