using Nardy.App.ViewModels;

namespace Nardy.App.Tests;

public sealed class ArchitectureTests
{
    private const string AppProject = "src/Nardy.App/Nardy.App.csproj";
    private const string CoreTestsProject = "tests/Nardy.Tests/Nardy.Tests.csproj";
    private const string PackagesFile = "src/Directory.Packages.props";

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
    public void Проект_App_не_ссылается_на_AI_Onnx()
    {
        Assert.DoesNotContain("Nardy.AI.Onnx", ReadRepoFile(AppProject));
    }

    [Fact]
    public void Сборка_App_не_ссылается_на_AI_Onnx()
    {
        var references = typeof(MainViewModel).Assembly.GetReferencedAssemblies().Select(name => name.Name);

        Assert.DoesNotContain("Nardy.AI.Onnx", references);
    }

    [Fact]
    public void Сборка_App_не_ссылается_на_ONNX_Runtime()
    {
        var references = typeof(MainViewModel).Assembly.GetReferencedAssemblies().Select(name => name.Name);

        Assert.DoesNotContain("Microsoft.ML.OnnxRuntime", references);
    }

    [Fact]
    public void AI_Onnx_не_ссылается_на_App()
    {
        Assert.DoesNotContain("Nardy.App", ReadRepoFile("src/Nardy.AI.Onnx/Nardy.AI.Onnx.csproj"));
    }

    [Fact]
    public void Тесты_Core_не_ссылаются_на_App()
    {
        Assert.DoesNotContain("Nardy.App", ReadRepoFile(CoreTestsProject));
    }

    [Fact]
    public void Core_не_ссылается_на_Avalonia()
    {
        var references = typeof(GameState).Assembly.GetReferencedAssemblies().Select(name => name.Name);

        Assert.DoesNotContain(references, name => name is not null && name.StartsWith("Avalonia", StringComparison.Ordinal));
    }

    [Fact]
    public void AI_не_ссылается_на_Avalonia()
    {
        var references = typeof(AiFactory).Assembly.GetReferencedAssemblies().Select(name => name.Name);

        Assert.DoesNotContain(references, name => name is not null && name.StartsWith("Avalonia", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("CommunityToolkit.Mvvm")]
    [InlineData("Avalonia.Headless")]
    [InlineData("Moq")]
    public void Запрещённые_пакеты_не_добавлены(string package)
    {
        Assert.DoesNotContain(package, ReadRepoFile(PackagesFile));
    }

    [Fact]
    public void Конструктор_модели_представления_не_принимает_IServiceProvider()
    {
        var parameters = typeof(MainViewModel).GetConstructors().SelectMany(ctor => ctor.GetParameters());

        Assert.DoesNotContain(parameters, parameter => parameter.ParameterType == typeof(IServiceProvider));
    }
}
