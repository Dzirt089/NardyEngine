using Nardy.App.Services;
using Nardy.App.Tests.Support;

namespace Nardy.App.Tests;

/// <summary>Розыгрыш первого хода (D-023): каждый бросает одну кость, больше — ходит первым и играет оба числа.</summary>
public sealed class OpeningRollTests
{
    private const int SeedCount = 200;
    private static readonly TimeSpan AiWait = TimeSpan.FromSeconds(60);

    [Fact]
    public void По_умолчанию_первый_ход_разыгрывается()
    {
        Assert.False(AppSettings.Default.SkipOpeningRoll);
    }

    [Fact]
    public void Розыгрыш_никогда_не_даёт_дубль()
    {
        var doubles = Openings().Count(opening => opening.Dice.IsDouble);

        Assert.Equal(0, doubles);
    }

    [Fact]
    public void Первым_ходит_тот_у_кого_больше_очков()
    {
        var wrong = Openings().Count(opening =>
            opening.First != (opening.Dice.First > opening.Dice.Second ? PlayerColor.White : PlayerColor.Black));

        Assert.Equal(0, wrong);
    }

    [Fact]
    public void Числа_розыгрыша_играются_первым_ходом()
    {
        var wrong = Openings().Count(opening => opening.Played != opening.Dice);

        Assert.Equal(0, wrong);
    }

    [Fact]
    public void Начинать_может_и_человек_и_соперник()
    {
        var starters = Openings().Select(opening => opening.First).Distinct().Count();

        Assert.Equal(2, starters);
    }

    [Fact]
    public void Если_выиграл_соперник_он_сразу_начинает_думать()
    {
        var idle = Openings().Count(opening => opening.First == PlayerColor.Black && !opening.AiThinking);

        Assert.Equal(0, idle);
    }

    [Fact]
    public void Итог_розыгрыша_виден_в_строке_состояния()
    {
        var silent = Openings().Count(opening => !opening.Status.StartsWith("Розыгрыш первого хода", StringComparison.Ordinal));

        Assert.Equal(0, silent);
    }

    [Fact]
    public void Без_розыгрыша_первыми_ходят_Белые()
    {
        var store = new MemorySettingsStore();
        store.Save(AppSettings.Default with { SkipOpeningRoll = true });
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, settings: store);

        fixture.ViewModel.Start();

        Assert.Equal(PlayerColor.White, fixture.ViewModel.Game.CurrentPlayer);
    }

    [Fact]
    public void Без_розыгрыша_число_розыгрыша_не_задано()
    {
        var store = new MemorySettingsStore();
        store.Save(AppSettings.Default with { SkipOpeningRoll = true });
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, settings: store);

        fixture.ViewModel.Start();

        Assert.Null(fixture.ViewModel.OpeningDice);
    }

    [Fact]
    public void Выключение_розыгрыша_сохраняется_в_настройках()
    {
        var store = new MemorySettingsStore();
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, settings: store);

        fixture.ViewModel.OpeningRoll = false;

        Assert.True(store.Load().Value.SkipOpeningRoll);
    }

    [Fact]
    public void Ручной_бросок_после_старта_не_перебрасывает_кубики_розыгрыша()
    {
        var opening = Openings().First(item => item.First == PlayerColor.White);
        var fixture = OpeningFixture(opening.Seed);
        fixture.ViewModel.Start();

        fixture.ViewModel.Roll();

        Assert.Equal(opening.Dice, fixture.ViewModel.Game.Dice);
    }

    [Fact]
    public async Task Итог_розыгрыша_остаётся_после_первого_хода_соперника()
    {
        var opening = Openings().First(item => item.First == PlayerColor.Black);
        var fixture = OpeningFixture(opening.Seed);
        fixture.ViewModel.Start();

        await fixture.Dispatcher.WaitForPostAsync(AiWait);
        fixture.Dispatcher.RunAll();

        Assert.StartsWith("Розыгрыш первого хода", fixture.ViewModel.StatusText, StringComparison.Ordinal);
    }

    private static ViewModelFixture OpeningFixture(int seed)
    {
        var store = new MemorySettingsStore();
        // Розыгрыш проверяется на «Новичке» (случайные ходы): 200 фикстур с MCTS-800 забивали бы CPU фоновыми задачами.
        store.Save(AppSettings.Default with { ManualRoll = true, Level = DifficultyLevel.Novice.Name, TutorialSeen = true });
        return new ViewModelFixture(seed, settings: store);
    }

    private static IReadOnlyList<Opening> Openings() =>
        Enumerable.Range(0, SeedCount).Select(seed =>
        {
            var fixture = OpeningFixture(seed);
            fixture.ViewModel.Start();
            var vm = fixture.ViewModel;
            return new Opening(seed, vm.OpeningDice ?? default, vm.Game.CurrentPlayer, vm.Game.Dice ?? default, vm.IsAiThinking, vm.StatusText);
        }).ToList();

    private sealed record Opening(int Seed, Dice Dice, PlayerColor First, Dice Played, bool AiThinking, string Status);
}
