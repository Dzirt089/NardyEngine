using System.Reflection;

namespace Nardy.App.Services;

/// <summary>Версия приложения (спека 22, §3): единый источник — сборка Nardy.App (Version из корневого Directory.Build.props).</summary>
public static class AppVersion
{
    private const string Prefix = "Версия ";

    /// <summary>Версия из AssemblyInformationalVersion сборки App без метаданных сборки.</summary>
    public static string Current { get; } = Read();

    /// <summary>Строка для шторки «Подробности»: «Версия 0.2-preview».</summary>
    public static string Display => Prefix + Current;

    private static string Read()
    {
        var assembly = typeof(AppVersion).Assembly;
        var informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(informational))
        {
            var plus = informational.IndexOf('+', StringComparison.Ordinal);
            return plus >= 0 ? informational[..plus] : informational;
        }

        return assembly.GetName().Version?.ToString(3) ?? "неизвестно";
    }
}
