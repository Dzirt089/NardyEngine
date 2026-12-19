namespace Nardy.App.Services;

/// <summary>Отделка доски (спека 20): цвета поля, пунктов и рамки; цвета окна задаёт тема.</summary>
public sealed class BoardStyle : Enumeration
{
    /// <summary>Светлое дерево — прежняя доска.</summary>
    public static readonly BoardStyle Wood = new(1, "Wood");

    /// <summary>Зелёное сукно с кремовыми и бордовыми пунктами.</summary>
    public static readonly BoardStyle Felt = new(2, "Felt");

    /// <summary>Тёмное дерево (орех) с клёновыми и красными пунктами.</summary>
    public static readonly BoardStyle Walnut = new(3, "Walnut");

    private BoardStyle(int id, string name)
        : base(id, name)
    {
    }
}
