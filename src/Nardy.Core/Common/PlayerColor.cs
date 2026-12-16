namespace Nardy.Core;

/// <summary>Цвет игрока.</summary>
public sealed class PlayerColor : Enumeration
{
    /// <summary>Белые: идут с пункта 24 к пункту 1, дом — пункты 1..6.</summary>
    public static readonly PlayerColor White = new(1, "White");

    /// <summary>Чёрные: идут с пункта 1 к пункту 24, дом — пункты 19..24.</summary>
    public static readonly PlayerColor Black = new(2, "Black");

    private PlayerColor(int id, string name)
        : base(id, name)
    {
    }

    /// <summary>Возвращает цвет соперника.</summary>
    /// <returns>Противоположный цвет.</returns>
    public PlayerColor Opponent() => ReferenceEquals(this, White) ? Black : White;
}
