using Nardy.App.Services;
using Nardy.App.Tests.Support;

namespace Nardy.App.Tests;

/// <summary>
/// Розыгрыш первого хода (D-023): каждый бросает одну кость, больше — ходит первым и играет оба числа.
/// В партии с ИИ розыгрыш цвета теперь идёт через баннер (<c>ColorDrawTests</c>); здесь — старая механика партии с другом.
/// </summary>
public sealed class OpeningRollTests
{
    private const int SeedCount = 60;

    private static MemorySettingsStore Settings(bool skipOpeningRoll)
    {
        var store = new MemorySettingsStore();
        // «Новичок»: 60 фикстур с MCTS-800 забивали бы CPU фоновыми задачами.
        store.Save(AppSettings.Default with
        {
            ManualRoll = true,
            SkipOpeningRoll = skipOpeningRoll,
            Level = DifficultyLevel.Novice.Name,
            TutorialSeen = true,
        });
        return store;
    }

    [Fact]
    public void Розыгрыш_никогда_не_даёт_дубль()
    {
        var doubles = Openings().Count(opening => opening.Dice.IsDouble);

        Assert.Equal(0, doubles);
    }

    [Fact]
    public void Первыми_ходят_те_у_кого_больше_очков()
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
    public void Начинать_может_и_Белый_и_Чёрный()
    {
        var starters = Openings().Select(opening => opening.First).Distinct().Count();

        Assert.Equal(2, starters);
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
        var fixture = FriendFixture(ViewModelFixture.SeedWithoutDouble, skipOpeningRoll: true);

        Assert.Equal(PlayerColor.White, fixture.ViewModel.Game.CurrentPlayer);
    }

    [Fact]
    public void Без_розыгрыша_число_розыгрыша_не_задано()
    {
        var fixture = FriendFixture(ViewModelFixture.SeedWithoutDouble, skipOpeningRoll: true);

        Assert.Null(fixture.ViewModel.OpeningDice);
    }

    [Fact]
    public void Выключение_розыгрыша_сохраняется_в_настройках()
    {
        var store = Settings(skipOpeningRoll: false);
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, settings: store);

        fixture.ViewModel.OpeningRoll = false;

        Assert.True(store.Load().Value.SkipOpeningRoll);
    }

    [Fact]
    public void В_партии_с_ИИ_устаревшая_настройка_пропуска_не_отменяет_розыгрыш_цвета()
    {
        var fixture = new ViewModelFixture(
            ViewModelFixture.SeedWithoutDouble,
            settings: Settings(skipOpeningRoll: true),
            autoColorDraw: false);

        Assert.True(fixture.ViewModel.IsColorDrawOpen);
    }

    private static ViewModelFixture FriendFixture(int seed, bool skipOpeningRoll)
    {
        var fixture = new ViewModelFixture(seed, settings: Settings(skipOpeningRoll));
        fixture.ViewModel.OpenFriendGameCommand.Execute(null);
        fixture.ViewModel.PlayCommand.Execute(null);
        return fixture;
    }

    private static IReadOnlyList<Opening> Openings() =>
        Enumerable.Range(0, SeedCount).Select(seed =>
        {
            var fixture = FriendFixture(seed, skipOpeningRoll: false);
            var vm = fixture.ViewModel;

            return new Opening(seed, vm.OpeningDice ?? default, vm.Game.CurrentPlayer, vm.Game.Dice ?? default, vm.StatusText);
        }).ToList();

    private sealed record Opening(int Seed, Dice Dice, PlayerColor First, Dice Played, string Status);
}
