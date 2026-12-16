namespace Nardy.Tests;

public sealed class PlayerColorTests
{
    [Fact]
    public void Соперник_белых_чёрные()
    {
        Assert.Same(PlayerColor.Black, PlayerColor.White.Opponent());
    }

    [Fact]
    public void Соперник_чёрных_белые()
    {
        Assert.Same(PlayerColor.White, PlayerColor.Black.Opponent());
    }

    [Fact]
    public void Соперник_соперника_это_сам_игрок()
    {
        Assert.Same(PlayerColor.White, PlayerColor.White.Opponent().Opponent());
    }
}
