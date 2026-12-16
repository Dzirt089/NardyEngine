using System.Reflection;
using System.Text.RegularExpressions;

namespace Nardy.Tests;

/// <summary>
/// D-001, AGENTS_NARDY.md §1: Core не содержит ветвлений по варианту — вариант известен только реализациям <see cref="IRules"/>.
/// </summary>
public sealed class CoreVariantIndependenceTests
{
    private static readonly string[] RuleImplementations = ["ShortRules.cs", "LongRules.cs"];

    /// <summary>Обращение к значению варианта, сравнение с вариантом или переключение по нему.</summary>
    private static readonly Regex VariantBranching = new(
        @"NardyVariant\s*\.\s*(Short|Long)|\.\s*Variant\b|\bvariant\b\s*(==|!=|is\b)|switch\s*\(.*[Vv]ariant",
        RegexOptions.Compiled);

    private static string CoreDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "NardyEngine.sln")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return Path.Combine(directory!.FullName, "src", "Nardy.Core");
    }

    private static IEnumerable<(string File, string Line)> CodeLines(Func<string, bool> includeFile)
    {
        var separator = Path.DirectorySeparatorChar;
        var files = Directory.GetFiles(CoreDirectory(), "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{separator}obj{separator}") && !path.Contains($"{separator}bin{separator}"))
            .Where(path => includeFile(Path.GetFileName(path)));
        foreach (var file in files)
        {
            foreach (var line in File.ReadAllLines(file))
            {
                var code = line.Trim();
                if (!code.StartsWith("//", StringComparison.Ordinal))
                {
                    yield return (Path.GetFileName(file), code);
                }
            }
        }
    }

    [Fact]
    public void Core_не_ветвится_по_варианту_вне_самих_правил()
    {
        var offenders = CodeLines(name => !RuleImplementations.Contains(name) && name != "NardyVariant.cs")
            .Where(entry => VariantBranching.IsMatch(entry.Line))
            .Select(entry => $"{entry.File}: {entry.Line}")
            .ToList();
        Assert.Empty(offenders);
    }

    [Fact]
    public void Проверка_находит_вариант_в_реализациях_правил()
    {
        var found = CodeLines(name => RuleImplementations.Contains(name)).Any(entry => VariantBranching.IsMatch(entry.Line));
        Assert.True(found);
    }

    [Fact]
    public void Проверка_читает_исходники_Core()
    {
        Assert.True(CodeLines(_ => true).Select(entry => entry.File).Distinct().Count() >= 10);
    }

    [Fact]
    public void Публичные_конструкторы_и_методы_GameState_не_принимают_вариант()
    {
        var parameters = typeof(GameState).GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
            .OfType<MethodBase>()
            .SelectMany(method => method.GetParameters())
            .Where(parameter => parameter.ParameterType == typeof(NardyVariant));
        Assert.Empty(parameters);
    }

    [Fact]
    public void Публичные_методы_Board_не_принимают_вариант()
    {
        var parameters = typeof(Board).GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
            .OfType<MethodBase>()
            .SelectMany(method => method.GetParameters())
            .Where(parameter => parameter.ParameterType == typeof(NardyVariant));
        Assert.Empty(parameters);
    }

    [Fact]
    public void Обе_реализации_правил_отдают_свой_вариант_через_IRules()
    {
        IRules[] rules = [new ShortRules(), new LongRules()];
        Assert.Equal(new[] { NardyVariant.Short, NardyVariant.Long }, rules.Select(r => r.Variant));
    }

    [Fact]
    public void GameState_одинаково_принимает_правила_любого_варианта()
    {
        IRules[] rules = [new ShortRules(), new LongRules()];
        var states = rules.Select(r => new GameState(r, PlayerColor.White)).ToList();
        Assert.All(states, state => Assert.Equal(GameStatus.InProgress, state.Status));
    }
}
