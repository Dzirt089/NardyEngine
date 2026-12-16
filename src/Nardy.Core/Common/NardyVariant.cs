namespace Nardy.Core;

/// <summary>Вариант нард.</summary>
public sealed class NardyVariant : Enumeration
{
    /// <summary>Короткие нарды (Short Backgammon).</summary>
    public static readonly NardyVariant Short = new(1, "Short");

    /// <summary>Длинные нарды.</summary>
    public static readonly NardyVariant Long = new(2, "Long");

    private NardyVariant(int id, string name)
        : base(id, name)
    {
    }
}
