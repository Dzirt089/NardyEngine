namespace Nardy.App.Services;

/// <summary>Тема оформления: светлая или тёмная. Это `Enumeration`, а не `enum` (AGENTS.md §2, §10).</summary>
public sealed class AppTheme : Enumeration
{
    /// <summary>Светлая тема.</summary>
    public static readonly AppTheme Light = new(1, "Light");

    /// <summary>Тёмная тема.</summary>
    public static readonly AppTheme Dark = new(2, "Dark");

    private AppTheme(int id, string name)
        : base(id, name)
    {
    }

    /// <summary>Тема тёмная.</summary>
    public bool IsDark => ReferenceEquals(this, Dark);
}
