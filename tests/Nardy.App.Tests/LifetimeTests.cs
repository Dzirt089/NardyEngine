namespace Nardy.App.Tests;

/// <summary>
/// Проверки по исходникам (без запуска Avalonia): обе головы создают приложение одним общим методом, а приложение умеет
/// и оконный, и однодисплейный жизненный цикл (Android). Сам запуск на Android этими тестами не проверяется.
/// </summary>
public sealed class LifetimeTests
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

    [Theory]
    [InlineData("src/Nardy.App.Desktop/Program.cs")]
    [InlineData("src/Nardy.App.Android/MainActivity.cs")]
    public void Голова_создаёт_приложение_общим_методом_композиции(string headFile)
    {
        var text = ReadRepoFile(headFile);
        Assert.Contains("AppComposition.CreateAppBuilder(", text);
        Assert.DoesNotContain("new NardyApplication", text);
        Assert.DoesNotContain("GetRequiredService<MainViewModel>", text);
    }

    [Fact]
    public void Приложение_обрабатывает_оконный_и_однодисплейный_жизненный_цикл()
    {
        var text = ReadRepoFile("src/Nardy.App/NardyApplication.axaml.cs");
        Assert.Contains("IClassicDesktopStyleApplicationLifetime", text);
        Assert.Contains("ISingleViewApplicationLifetime", text);
        Assert.Contains("new GameScreen", text);
    }

    [Fact]
    public void Android_активность_имеет_тему_AppCompat()
    {
        var activity = ReadRepoFile("src/Nardy.App.Android/MainActivity.cs");
        Assert.Contains("Theme = \"@style/Theme.AppCompat.NoActionBar\"", activity);
    }

    [Fact]
    public void Ci_android_отдельной_задачей_без_включения_в_решение()
    {
        var ci = ReadRepoFile(".github/workflows/ci.yml");
        Assert.Contains("src/Nardy.App.Android", ci);
        Assert.DoesNotContain("Nardy.App.Android", ReadRepoFile("NardyEngine.sln"));
    }
}
