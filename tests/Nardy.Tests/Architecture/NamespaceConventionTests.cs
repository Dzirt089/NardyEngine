namespace Nardy.Tests;

/// <summary>У Core одно пространство имён на проект (backend.md §4).</summary>
public sealed class NamespaceConventionTests
{
    [Fact]
    public void Все_публичные_типы_Core_лежат_в_пространстве_Nardy_Core()
    {
        var misplaced = typeof(Board).Assembly.GetExportedTypes()
            .Where(type => type.Namespace != "Nardy.Core")
            .Select(type => type.FullName)
            .ToList();
        Assert.Empty(misplaced);
    }

    [Fact]
    public void Классы_Core_запечатаны_если_не_абстрактны_и_не_статичны()
    {
        var open = typeof(Board).Assembly.GetExportedTypes()
            .Where(type => type.IsClass && !type.IsAbstract && !type.IsSealed)
            .Select(type => type.FullName)
            .ToList();
        Assert.Empty(open);
    }

    [Fact]
    public void Состояние_партии_не_определяется_через_enum_в_публичном_API()
    {
        var enums = typeof(Board).Assembly.GetExportedTypes()
            .Where(type => type.IsEnum)
            .Select(type => type.FullName)
            .ToList();
        Assert.Empty(enums);
    }
}
