using Nardy.App.Controls;
using Nardy.App.Services;
using Nardy.App.Tests.Support;
using Nardy.App.ViewModels;

namespace Nardy.App.Tests;

/// <summary>Этап 20 «Ощущение»: стиль доски, скорость анимаций, номера пунктов, стрелки соперника, звук и вибрация.</summary>
public sealed class FeelTests
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(60);

    private static ViewModelFixture Fixture(RecordingFeedback? feedback = null, ISettingsStore? settings = null)
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, settings: settings, feedback: feedback);
        fixture.ViewModel.SelectedLevel = fixture.ViewModel.Levels[0];
        fixture.ViewModel.NewGame();
        return fixture;
    }

    private static MemorySettingsStore ManualStore()
    {
        var store = new MemorySettingsStore();
        store.Save(AppSettings.Default with { ManualRoll = true, SkipOpeningRoll = true });
        return store;
    }

    private static Board LastCheckerPosition() =>
        Board.CreateEmpty()
            .WithHome(PlayerColor.White, 14)
            .WithPoint(Point.FromNumber(1), PlayerColor.White, 1)
            .WithPoint(Point.FromNumber(13), PlayerColor.Black, 15);

    [Fact]
    public void Классическая_доска_совпадает_со_светлой_палитрой()
    {
        Assert.Equal(BoardPalette.Light, BoardPalette.For(false, BoardStyle.Wood));
    }

    [Fact]
    public void Сукно_меняет_цвет_поля()
    {
        Assert.NotEqual(BoardPalette.Light.Field, BoardPalette.For(false, BoardStyle.Felt).Field);
    }

    [Fact]
    public void Тёмное_дерево_меняет_цвет_поля()
    {
        Assert.NotEqual(BoardPalette.Light.Field, BoardPalette.For(false, BoardStyle.Walnut).Field);
    }

    [Fact]
    public void Стиль_доски_не_меняет_цвета_окна()
    {
        Assert.Equal(BoardPalette.Dark.WindowBackground, BoardPalette.For(true, BoardStyle.Felt).WindowBackground);
    }

    [Fact]
    public void Обычная_скорость_не_меняет_полёт_шашки()
    {
        Assert.Equal(MotionPacing.FlightMs(byHuman: true), MotionPacing.FlightMs(true, AnimationSpeed.Normal));
    }

    [Fact]
    public void Быстрая_скорость_укорачивает_полёт_шашки()
    {
        Assert.True(MotionPacing.FlightMs(false, AnimationSpeed.Fast) < MotionPacing.FlightMs(false, AnimationSpeed.Normal));
    }

    [Fact]
    public void Медленная_скорость_удлиняет_паузу_соперника()
    {
        Assert.True(MotionPacing.PauseBetweenStepsMs(false, AnimationSpeed.Slow) > MotionPacing.PauseBetweenStepsMs(false, AnimationSpeed.Normal));
    }

    [Fact]
    public void Выбранный_стиль_доски_попадает_в_снимок()
    {
        var viewModel = Fixture().ViewModel;
        viewModel.SelectedBoardStyle = viewModel.BoardStyles.Single(option => option.Style == BoardStyle.Felt);

        Assert.Equal(BoardStyle.Felt, viewModel.Board.Style);
    }

    [Fact]
    public void Стиль_доски_сохраняется_в_настройках()
    {
        var store = ManualStore();
        var viewModel = Fixture(settings: store).ViewModel;
        viewModel.SelectedBoardStyle = viewModel.BoardStyles.Single(option => option.Style == BoardStyle.Walnut);

        Assert.Equal(BoardStyle.Walnut.Name, store.Load().Value.BoardStyle);
    }

    [Fact]
    public void Стиль_доски_читается_из_настроек()
    {
        var store = new MemorySettingsStore();
        store.Save(AppSettings.Default with { ManualRoll = true, SkipOpeningRoll = true, BoardStyle = BoardStyle.Felt.Name });

        Assert.Equal(BoardStyle.Felt, Fixture(settings: store).ViewModel.SelectedBoardStyle.Style);
    }

    [Fact]
    public void Скорость_анимаций_попадает_в_снимок()
    {
        var viewModel = Fixture().ViewModel;
        viewModel.SelectedAnimationSpeed = viewModel.AnimationSpeeds.Single(option => option.Speed == AnimationSpeed.Fast);

        Assert.Equal(AnimationSpeed.Fast, viewModel.Board.Speed);
    }

    [Fact]
    public void Скорость_анимаций_сохраняется_в_настройках()
    {
        var store = ManualStore();
        var viewModel = Fixture(settings: store).ViewModel;
        viewModel.SelectedAnimationSpeed = viewModel.AnimationSpeeds.Single(option => option.Speed == AnimationSpeed.Slow);

        Assert.Equal(AnimationSpeed.Slow.Name, store.Load().Value.AnimationSpeed);
    }

    [Fact]
    public void Номера_пунктов_по_умолчанию_показаны()
    {
        Assert.True(Fixture().ViewModel.Board.ShowPointNumbers);
    }

    [Fact]
    public void Выключенные_номера_пунктов_попадают_в_снимок()
    {
        var viewModel = Fixture().ViewModel;
        viewModel.ShowPointNumbers = false;

        Assert.False(viewModel.Board.ShowPointNumbers);
    }

    [Fact]
    public void Выключенные_номера_пунктов_сохраняются()
    {
        var store = ManualStore();
        Fixture(settings: store).ViewModel.ShowPointNumbers = false;

        Assert.True(store.Load().Value.HidePointNumbers);
    }

    [Fact]
    public async Task После_хода_соперника_на_доске_есть_его_стрелки()
    {
        var fixture = Fixture();
        fixture.PlayHumanTurn();
        for (var attempt = 0; attempt < 600 && fixture.ViewModel.Game.CurrentPlayer != PlayerColor.White; attempt++)
        {
            await fixture.Dispatcher.WaitForPostAsync(Wait);
            fixture.Dispatcher.RunAll();
        }

        Assert.NotEmpty(fixture.ViewModel.Board.OpponentArrows);
    }

    [Fact]
    public void Ход_человека_не_рисует_стрелки_соперника()
    {
        var fixture = Fixture();
        fixture.ViewModel.Roll();
        fixture.ViewModel.PlayMove(fixture.ViewModel.Game.GetLegalMoves()[0]);

        Assert.Empty(fixture.ViewModel.Board.OpponentArrows);
    }

    [Fact]
    public void Стрелки_хода_соперника_по_умолчанию_показаны()
    {
        Assert.True(Fixture().ViewModel.ShowOpponentArrows);
    }

    [Fact]
    public async Task Выключенная_настройка_скрывает_стрелки_соперника_и_возвращает_их()
    {
        var fixture = Fixture();
        fixture.PlayHumanTurn();
        for (var attempt = 0; attempt < 600 && fixture.ViewModel.Game.CurrentPlayer != PlayerColor.White; attempt++)
        {
            await fixture.Dispatcher.WaitForPostAsync(Wait);
            fixture.Dispatcher.RunAll();
        }

        Assert.NotEmpty(fixture.ViewModel.Board.OpponentArrows);

        fixture.ViewModel.ShowOpponentArrows = false;
        Assert.Empty(fixture.ViewModel.Board.OpponentArrows);

        fixture.ViewModel.ShowOpponentArrows = true;
        Assert.NotEmpty(fixture.ViewModel.Board.OpponentArrows);
    }

    [Fact]
    public void Выключенные_стрелки_соперника_сохраняются()
    {
        var store = ManualStore();
        Fixture(settings: store).ViewModel.ShowOpponentArrows = false;

        Assert.True(store.Load().Value.HideOpponentArrows);
    }

    [Fact]
    public void Выключенные_стрелки_соперника_читаются_из_настроек()
    {
        var store = ManualStore();
        store.Save(store.Load().Value with { HideOpponentArrows = true });

        Assert.False(Fixture(settings: store).ViewModel.ShowOpponentArrows);
    }

    [Fact]
    public void Стрелки_в_один_ряд_получают_разные_изгибы()
    {
        var arrows = new[] { new HintArrow(6, 3), new HintArrow(8, 3) };

        Assert.Equal(new[] { 0, 1 }, BoardPainter.ArrowBends(arrows));
    }

    [Fact]
    public void Стрелки_в_разных_рядах_не_изгибаются()
    {
        var arrows = new[] { new HintArrow(13, 10), new HintArrow(8, 3) };

        Assert.Equal(new[] { 0, 0 }, BoardPainter.ArrowBends(arrows));
    }

    [Fact]
    public void Бросок_человека_даёт_сигнал_кубиков()
    {
        var feedback = new RecordingFeedback();
        Fixture(feedback).ViewModel.Roll();

        Assert.Contains(FeedbackCue.Dice, feedback.Cues);
    }

    [Fact]
    public void Шаг_человека_даёт_сигнал_хода()
    {
        var feedback = new RecordingFeedback();
        var viewModel = Fixture(feedback).ViewModel;
        viewModel.Roll();
        viewModel.PlayMove(viewModel.Game.GetLegalMoves()[0]);

        Assert.Contains(FeedbackCue.Move, feedback.Cues);
    }

    [Fact]
    public void Новая_партия_не_даёт_сигналов_пока_не_розыгран_цвет()
    {
        var feedback = new RecordingFeedback();
        var fixture = new ViewModelFixture(
            ViewModelFixture.SeedWithoutDouble,
            settings: ManualStore(),
            feedback: feedback,
            autoColorDraw: false);
        fixture.ViewModel.SelectedLevel = fixture.ViewModel.Levels[0];
        fixture.ViewModel.NewGame();

        Assert.Empty(feedback.Cues);
    }

    [Fact]
    public void Победа_даёт_один_сигнал_победы()
    {
        var feedback = new RecordingFeedback();
        var viewModel = Fixture(feedback).ViewModel;
        viewModel.LoadPosition(LastCheckerPosition(), PlayerColor.White);
        viewModel.Roll();
        viewModel.PlayMove(viewModel.Game.GetLegalMoves()[0]);
        viewModel.EndTurn();

        Assert.Single(feedback.Cues, cue => cue == FeedbackCue.Victory);
    }

    [Fact]
    public void Выключенные_звук_и_вибрация_глушат_сигналы()
    {
        var feedback = new RecordingFeedback();
        var viewModel = Fixture(feedback).ViewModel;
        viewModel.SoundEnabled = false;
        viewModel.VibrationEnabled = false;
        feedback.Clear();
        viewModel.LoadPosition(viewModel.Game.Board, PlayerColor.White);
        viewModel.Roll();

        Assert.Empty(feedback.Cues);
    }

    [Fact]
    public void Без_звука_вибрация_остаётся()
    {
        var feedback = new RecordingFeedback();
        var viewModel = Fixture(feedback).ViewModel;
        viewModel.SoundEnabled = false;
        feedback.Clear();
        viewModel.LoadPosition(viewModel.Game.Board, PlayerColor.White);
        viewModel.Roll();

        Assert.Equal((FeedbackCue.Dice, false, true), feedback.Played[0]);
    }

    [Fact]
    public void Выключенный_звук_сохраняется()
    {
        var store = ManualStore();
        Fixture(settings: store).ViewModel.SoundEnabled = false;

        Assert.True(store.Load().Value.Mute);
    }

    [Fact]
    public void Звук_кубиков_начинается_с_заголовка_RIFF()
    {
        Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(FeedbackSounds.Wav(FeedbackCue.Dice), 0, 4));
    }

    [Fact]
    public void Длина_WAV_совпадает_с_числом_отсчётов()
    {
        Assert.Equal(FeedbackSounds.WavHeaderBytes + (FeedbackSounds.Pcm(FeedbackCue.Victory).Length * 2), FeedbackSounds.Wav(FeedbackCue.Victory).Length);
    }

    [Fact]
    public void Звуки_не_превышают_полсекунды()
    {
        Assert.All(Enum.GetValues<FeedbackCue>(), cue => Assert.True(FeedbackSounds.Pcm(cue).Length <= FeedbackSounds.SampleRate / 2));
    }
}
