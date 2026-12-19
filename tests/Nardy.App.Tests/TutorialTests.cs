using Nardy.App.Services;
using Nardy.App.Tests.Support;

namespace Nardy.App.Tests;

/// <summary>Обучение при первом запуске (спека 22, §8): шаги, показ на первом запуске, закрытие и сохранение.</summary>
public sealed class TutorialTests
{
    private static MainViewModelScenario NewScenario() => new();

    [Fact]
    public void Обучение_состоит_из_четырёх_шагов()
    {
        Assert.Equal(4, TutorialSteps.All.Count);
    }

    [Fact]
    public void У_каждого_шага_есть_заголовок_и_текст()
    {
        Assert.All(TutorialSteps.All, step => Assert.False(string.IsNullOrWhiteSpace(step.Title) || string.IsNullOrWhiteSpace(step.Body)));
    }

    [Fact]
    public void Первый_запуск_открывает_обучение()
    {
        var scenario = NewScenario();

        Assert.True(scenario.Fixture.ViewModel.IsTutorialOpen);
    }

    [Fact]
    public void Закрытие_обучения_сохраняется_в_настройках()
    {
        var scenario = NewScenario();

        scenario.Fixture.ViewModel.CloseTutorialCommand.Execute(null);

        Assert.True(scenario.Fixture.Settings.Load().Value.TutorialSeen);
    }

    [Fact]
    public void Повторный_запуск_не_показывает_обучение()
    {
        var scenario = NewScenario();
        scenario.Fixture.ViewModel.CloseTutorialCommand.Execute(null);
        var second = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, settings: scenario.Fixture.Settings);

        Assert.False(second.ViewModel.IsTutorialOpen);
    }

    [Fact]
    public void Далее_переводит_ко_второму_шагу()
    {
        var scenario = NewScenario();

        scenario.Fixture.ViewModel.NextTutorialCommand.Execute(null);

        Assert.Equal(1, scenario.Fixture.ViewModel.TutorialStepIndex);
    }

    [Fact]
    public void Назад_на_первом_шаге_ничего_не_меняет()
    {
        var scenario = NewScenario();

        scenario.Fixture.ViewModel.PrevTutorialCommand.Execute(null);

        Assert.Equal(0, scenario.Fixture.ViewModel.TutorialStepIndex);
    }

    [Fact]
    public void Счётчик_шагов_показывает_первый_из_четырёх()
    {
        Assert.Equal("Шаг 1 из 4", NewScenario().Fixture.ViewModel.TutorialCounterText);
    }

    [Fact]
    public void Последний_шаг_отмечается()
    {
        var scenario = NewScenario();
        var viewModel = scenario.Fixture.ViewModel;
        for (var i = 0; i < 3; i++)
        {
            viewModel.NextTutorialCommand.Execute(null);
        }

        Assert.True(viewModel.IsLastTutorialStep);
    }

    [Fact]
    public void Кнопка_обучения_открывает_его_снова_с_первого_шага()
    {
        var scenario = NewScenario();
        var viewModel = scenario.Fixture.ViewModel;
        viewModel.NextTutorialCommand.Execute(null);
        viewModel.CloseTutorialCommand.Execute(null);

        viewModel.OpenTutorialCommand.Execute(null);

        Assert.True(viewModel.IsTutorialOpen && viewModel.TutorialStepIndex == 0);
    }

    private sealed class MainViewModelScenario
    {
        public MainViewModelScenario()
        {
            // tutorialSeen: false — хранилище по умолчанию без отметки TutorialSeen, как при первом запуске.
            Fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, tutorialSeen: false);
            Fixture.ViewModel.SelectedLevel = Fixture.ViewModel.Levels[0];
            Fixture.ViewModel.NewGame();
        }

        public ViewModelFixture Fixture { get; }
    }
}
