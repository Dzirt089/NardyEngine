using System.Reflection;

namespace Nardy.Tests;

/// <summary>Архитектурные тесты: Nardy.Core ссылается только на System.* (AGENTS.md §1).</summary>
public sealed class LayerBoundaryTests
{
    private static readonly string[] AllowedPrefixes = ["System", "netstandard", "mscorlib"];

    private static readonly string[] ForbiddenIoPrefixes =
    [
        "System.IO", "System.Net", "System.Data", "System.Windows", "System.Drawing", "System.Diagnostics.Process",
    ];

    private static readonly string[] ForbiddenFrameworkNames =
    [
        "Avalonia", "SkiaSharp", "Microsoft.Maui", "Microsoft.Extensions", "Microsoft.ML.OnnxRuntime", "xunit",
    ];

    private static IReadOnlyList<string> ReferencedNames() =>
        typeof(Board).Assembly.GetReferencedAssemblies()
            .Select(name => name.Name ?? string.Empty)
            .ToList();

    [Fact]
    public void Core_ссылается_только_на_системные_сборки()
    {
        var foreign = ReferencedNames()
            .Where(name => !AllowedPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)))
            .ToList();
        Assert.Empty(foreign);
    }

    [Fact]
    public void Core_не_ссылается_на_ввод_вывод_сеть_и_базы_данных()
    {
        var io = ReferencedNames()
            .Where(name => ForbiddenIoPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)))
            .ToList();
        Assert.Empty(io);
    }

    [Fact]
    public void Core_не_ссылается_на_UI_ONNX_и_логирование()
    {
        var frameworks = ReferencedNames()
            .Where(name => ForbiddenFrameworkNames.Any(prefix => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
            .ToList();
        Assert.Empty(frameworks);
    }

    [Fact]
    public void Core_не_ссылается_на_слои_выше_себя()
    {
        var upper = ReferencedNames()
            .Where(name => name.StartsWith("Nardy.", StringComparison.Ordinal))
            .ToList();
        Assert.Empty(upper);
    }

    [Fact]
    public void Сборка_Core_называется_Nardy_Core()
    {
        Assert.Equal("Nardy.Core", typeof(Board).Assembly.GetName().Name);
    }
}
