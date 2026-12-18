using Nardy.App.Services;
using Nardy.App.Tests.Support;

namespace Nardy.App.Tests;

/// <summary>Честность кубиков (спека 17, §3.4): равномерность и независимость от ИИ.</summary>
public sealed class DiceFairnessTests
{
    private const int Outcomes = 36;
    private const int RollsPerOutcome = 1000;

    // Критическое значение хи-квадрат при 35 степенях свободы и p = 0,001: ложная тревога — один прогон из тысячи.
    private const double ChiSquareCritical = 66.62;

    private static readonly TimeSpan AiWait = TimeSpan.FromSeconds(60);

    [Fact]
    public void Криптостойкие_кубики_равномерны_по_36_исходам()
    {
        var random = new CryptoDiceRandom();
        var counts = new int[Outcomes];
        for (var roll = 0; roll < Outcomes * RollsPerOutcome; roll++)
        {
            var dice = Dice.Roll(random);
            counts[((dice.First - 1) * Dice.MaxValue) + dice.Second - 1]++;
        }

        var chiSquare = counts.Sum(count => Math.Pow(count - RollsPerOutcome, 2) / RollsPerOutcome);

        Assert.True(chiSquare < ChiSquareCritical, $"хи-квадрат {chiSquare}");
    }

    [Fact]
    public void Приложение_бросает_кубики_криптостойким_генератором()
    {
        Assert.IsType<CryptoDiceRandom>(new SystemRandomFactory().CreateDice());
    }

    [Fact]
    public void Генератор_кубиков_по_умолчанию_совпадает_с_обычным()
    {
        IRandomFactory factory = new FixedRandomFactory(7);

        Assert.Equal(factory.Create().Next(), factory.CreateDice().Next());
    }

    [Fact]
    public async Task Кубики_после_хода_соперника_не_зависят_от_уровня_ИИ()
    {
        var first = await SecondHumanRoll(levelIndex: 0);
        var second = await SecondHumanRoll(levelIndex: 1);

        Assert.Equal(first, second);
    }

    private static async Task<Dice?> SecondHumanRoll(int levelIndex)
    {
        var store = new MemorySettingsStore();
        store.Save(AppSettings.Default);
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, settings: store);
        fixture.ViewModel.SelectedLevel = fixture.ViewModel.Levels[levelIndex];
        fixture.ViewModel.NewGame();
        fixture.PlayHumanTurn();
        await fixture.Dispatcher.WaitForPostAsync(AiWait);
        fixture.Dispatcher.RunAll();
        return fixture.ViewModel.Game.Dice;
    }
}
