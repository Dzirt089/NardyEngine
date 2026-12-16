namespace Nardy.Core;

/// <summary>Состояние партии.</summary>
public sealed class GameStatus : Enumeration
{
    /// <summary>Партия продолжается.</summary>
    public static readonly GameStatus InProgress = new(1, "InProgress");

    /// <summary>Партия окончена победой: выброшены все 15 шашек.</summary>
    public static readonly GameStatus FinishedByWin = new(2, "FinishedByWin");

    /// <summary>Партия окончена сдачей одного из игроков.</summary>
    public static readonly GameStatus FinishedByResign = new(3, "FinishedByResign");

    private GameStatus(int id, string name)
        : base(id, name)
    {
    }

    /// <summary>Признак того, что партия завершена.</summary>
    public bool IsFinished => !ReferenceEquals(this, InProgress);
}
