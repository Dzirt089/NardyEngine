namespace Nardy.App.Services;

/// <summary>Генераторы с seed из системного источника: партии в приложении не повторяются. Кубики — криптостойкие (D-022).</summary>
public sealed class SystemRandomFactory : IRandomFactory
{
    /// <inheritdoc />
    public Random Create() => new(Random.Shared.Next());

    /// <inheritdoc />
    public Random CreateDice() => new CryptoDiceRandom();
}
