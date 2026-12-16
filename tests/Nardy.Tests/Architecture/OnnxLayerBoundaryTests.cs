using System.Reflection;

namespace Nardy.Tests;

/// <summary>Архитектурные тесты: Nardy.AI.Onnx — единственный слой с ONNX Runtime (AGENTS_NARDY.md §5, D-006).</summary>
public sealed class OnnxLayerBoundaryTests
{
    private static readonly string[] AllowedPrefixes =
        ["System", "netstandard", "mscorlib", "Nardy.Core", "Nardy.AI", "Microsoft.ML.OnnxRuntime"];

    private static readonly string[] ForbiddenPrefixes =
        ["Avalonia", "SkiaSharp", "Microsoft.Maui", "Microsoft.Extensions", "xunit"];

    private static readonly Assembly OnnxAssembly = typeof(OnnxEvaluator).Assembly;

    private static IReadOnlyList<string> ReferencedNames() =>
        OnnxAssembly.GetReferencedAssemblies().Select(name => name.Name ?? string.Empty).ToList();

    [Fact]
    public void Onnx_слой_ссылается_только_на_разрешённые_сборки()
    {
        var foreign = ReferencedNames()
            .Where(name => !AllowedPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)))
            .ToList();
        Assert.Empty(foreign);
    }

    [Fact]
    public void Onnx_слой_не_ссылается_на_UI_и_логирование()
    {
        var forbidden = ReferencedNames()
            .Where(name => ForbiddenPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
            .ToList();
        Assert.Empty(forbidden);
    }

    [Fact]
    public void Onnx_слой_ссылается_на_ONNX_Runtime()
    {
        Assert.Contains("Microsoft.ML.OnnxRuntime", ReferencedNames());
    }

    [Fact]
    public void Onnx_слой_не_ссылается_на_слои_выше_себя()
    {
        var upper = ReferencedNames()
            .Where(name => name.StartsWith("Nardy.", StringComparison.Ordinal))
            .Where(name => name != "Nardy.Core" && name != "Nardy.AI")
            .ToList();
        Assert.Empty(upper);
    }

    [Fact]
    public void Все_публичные_типы_лежат_в_пространстве_Nardy_AI_Onnx()
    {
        var misplaced = OnnxAssembly.GetExportedTypes()
            .Where(type => type.Namespace != "Nardy.AI.Onnx")
            .Select(type => type.FullName)
            .ToList();
        Assert.Empty(misplaced);
    }

    [Fact]
    public void Классы_Onnx_слоя_запечатаны_если_не_абстрактны_и_не_статичны()
    {
        var open = OnnxAssembly.GetExportedTypes()
            .Where(type => type.IsClass && !type.IsAbstract && !type.IsSealed)
            .Select(type => type.FullName)
            .ToList();
        Assert.Empty(open);
    }

    [Fact]
    public void Сборка_называется_Nardy_AI_Onnx()
    {
        Assert.Equal("Nardy.AI.Onnx", OnnxAssembly.GetName().Name);
    }

    [Fact]
    public void Порт_оценщика_объявлен_в_AI_а_не_в_Onnx_слое()
    {
        Assert.Equal("Nardy.AI", typeof(IPositionEvaluator).Assembly.GetName().Name);
    }
}
