using System.Reflection;

namespace Nardy.Tests;

/// <summary>Архитектурные тесты: Nardy.AI ссылается только на Nardy.Core и System.* (backend.md §1).</summary>
public sealed class AiLayerBoundaryTests
{
    private static readonly string[] SystemPrefixes = ["System", "netstandard", "mscorlib"];

    private static readonly string[] ForbiddenPrefixes =
    [
        "Avalonia", "SkiaSharp", "Microsoft.Maui", "Microsoft.Extensions", "Microsoft.ML.OnnxRuntime", "Onnx", "xunit",
        "System.IO", "System.Net", "System.Windows", "System.Drawing",
    ];

    private static readonly Assembly AiAssembly = typeof(HeuristicEvaluator).Assembly;

    private static IReadOnlyList<string> ReferencedNames() =>
        AiAssembly.GetReferencedAssemblies().Select(name => name.Name ?? string.Empty).ToList();

    [Fact]
    public void AI_ссылается_только_на_Core_и_системные_сборки()
    {
        var foreign = ReferencedNames()
            .Where(name => name != "Nardy.Core")
            .Where(name => !SystemPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)))
            .ToList();
        Assert.Empty(foreign);
    }

    [Fact]
    public void AI_не_ссылается_на_ONNX_UI_логирование_и_ввод_вывод()
    {
        var forbidden = ReferencedNames()
            .Where(name => ForbiddenPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
            .ToList();
        Assert.Empty(forbidden);
    }

    [Fact]
    public void AI_ссылается_на_Core()
    {
        Assert.Contains("Nardy.Core", ReferencedNames());
    }

    [Fact]
    public void AI_не_ссылается_на_слои_выше_себя()
    {
        var upper = ReferencedNames()
            .Where(name => name.StartsWith("Nardy.", StringComparison.Ordinal) && name != "Nardy.Core")
            .ToList();
        Assert.Empty(upper);
    }

    [Fact]
    public void Все_публичные_типы_AI_лежат_в_пространстве_Nardy_AI()
    {
        var misplaced = AiAssembly.GetExportedTypes()
            .Where(type => type.Namespace != "Nardy.AI")
            .Select(type => type.FullName)
            .ToList();
        Assert.Empty(misplaced);
    }

    [Fact]
    public void Классы_AI_запечатаны_если_не_абстрактны_и_не_статичны()
    {
        var open = AiAssembly.GetExportedTypes()
            .Where(type => type.IsClass && !type.IsAbstract && !type.IsSealed)
            .Select(type => type.FullName)
            .ToList();
        Assert.Empty(open);
    }

    [Fact]
    public void Сборка_AI_называется_Nardy_AI()
    {
        Assert.Equal("Nardy.AI", AiAssembly.GetName().Name);
    }
}
