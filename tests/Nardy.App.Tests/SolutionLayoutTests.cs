namespace Nardy.App.Tests;

/// <summary>Проверяет раскладку решения: Android-голова не входит в sln, иначе без workload android ломается настольная сборка (D-012).</summary>
public sealed class SolutionLayoutTests
{
    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "NardyEngine.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Корень репозитория не найден.");
    }

    [Fact]
    public void Android_голова_не_входит_в_решение()
    {
        var solution = File.ReadAllText(Path.Combine(RepositoryRoot(), "NardyEngine.sln"));

        Assert.DoesNotContain("Nardy.App.Android", solution);
    }

    [Fact]
    public void Каркас_Android_головы_существует()
    {
        var project = Path.Combine(RepositoryRoot(), "src", "Nardy.App.Android", "Nardy.App.Android.csproj");

        Assert.True(File.Exists(project));
    }

    [Fact]
    public void Android_голова_вкладывает_нативный_ONNX_Runtime()
    {
        var project = File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "Nardy.App.Android", "Nardy.App.Android.csproj"));

        Assert.Contains("libonnxruntime.so", project);
    }

    [Fact]
    public void Android_голова_ссылается_на_общий_Nardy_App()
    {
        var project = File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "Nardy.App.Android", "Nardy.App.Android.csproj"));

        Assert.Contains("Nardy.App.csproj", project);
    }

    [Fact]
    public void Общий_вид_партии_лежит_в_Nardy_App()
    {
        var view = Path.Combine(RepositoryRoot(), "src", "Nardy.App", "Views", "GameScreen.axaml");

        Assert.True(File.Exists(view));
    }
}
