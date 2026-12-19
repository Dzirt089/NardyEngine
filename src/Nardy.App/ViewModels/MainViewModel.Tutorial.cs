using System.Globalization;
using Nardy.App.Services;

namespace Nardy.App.ViewModels;

/// <summary>Обучение при первом запуске (спека 22, §8): четыре шага поверх лобби и повторный показ кнопкой «Обучение».</summary>
public sealed partial class MainViewModel
{
    private DelegateCommand _nextTutorialCommand = null!;
    private DelegateCommand _prevTutorialCommand = null!;
    private DelegateCommand _closeTutorialCommand = null!;
    private DelegateCommand _openTutorialCommand = null!;
    private bool _isTutorialOpen;
    private bool _tutorialSeen;
    private int _tutorialStepIndex;

    /// <summary>Шаги обучения открыты.</summary>
    public bool IsTutorialOpen
    {
        get => _isTutorialOpen;
        private set => SetProperty(ref _isTutorialOpen, value);
    }

    /// <summary>Номер текущего шага обучения с нуля.</summary>
    public int TutorialStepIndex
    {
        get => _tutorialStepIndex;
        private set
        {
            if (SetProperty(ref _tutorialStepIndex, value))
            {
                OnPropertyChanged(nameof(TutorialStep));
                OnPropertyChanged(nameof(TutorialTitle));
                OnPropertyChanged(nameof(TutorialBody));
                OnPropertyChanged(nameof(TutorialCounterText));
                OnPropertyChanged(nameof(IsLastTutorialStep));
                OnPropertyChanged(nameof(CanGoBackTutorial));
            }
        }
    }

    /// <summary>Текущий шаг обучения.</summary>
    public TutorialStep TutorialStep => TutorialSteps.All[_tutorialStepIndex];

    /// <summary>Заголовок текущего шага обучения.</summary>
    public string TutorialTitle => TutorialStep.Title;

    /// <summary>Текст текущего шага обучения.</summary>
    public string TutorialBody => TutorialStep.Body;

    /// <summary>Счётчик шагов: «Шаг 1 из 4».</summary>
    public string TutorialCounterText =>
        string.Create(CultureInfo.CurrentCulture, $"Шаг {_tutorialStepIndex + 1} из {TutorialSteps.All.Count}");

    /// <summary>Открыт последний шаг обучения.</summary>
    public bool IsLastTutorialStep => _tutorialStepIndex >= TutorialSteps.All.Count - 1;

    /// <summary>Можно вернуться к предыдущему шагу обучения.</summary>
    public bool CanGoBackTutorial => _tutorialStepIndex > 0;

    /// <summary>Команда «Далее»: следующий шаг обучения.</summary>
    public DelegateCommand NextTutorialCommand => _nextTutorialCommand;

    /// <summary>Команда «Назад»: предыдущий шаг обучения.</summary>
    public DelegateCommand PrevTutorialCommand => _prevTutorialCommand;

    /// <summary>Команда «Понятно» и «Пропустить»: закрыть обучение и сохранить отметку о показе.</summary>
    public DelegateCommand CloseTutorialCommand => _closeTutorialCommand;

    /// <summary>Команда «Обучение» в лобби: открыть обучение заново с первого шага.</summary>
    public DelegateCommand OpenTutorialCommand => _openTutorialCommand;

    private void InitTutorial()
    {
        _nextTutorialCommand = new DelegateCommand(_ => MoveTutorial(1));
        _prevTutorialCommand = new DelegateCommand(_ => MoveTutorial(-1));
        _closeTutorialCommand = new DelegateCommand(_ => CloseTutorial());
        _openTutorialCommand = new DelegateCommand(_ => OpenTutorial());
    }

    private void MoveTutorial(int delta)
    {
        var next = _tutorialStepIndex + delta;
        if (next < 0 || next >= TutorialSteps.All.Count)
        {
            return;
        }

        TutorialStepIndex = next;
    }

    private void OpenTutorial()
    {
        TutorialStepIndex = 0;
        IsTutorialOpen = true;
    }

    private void CloseTutorial()
    {
        _tutorialSeen = true;
        IsTutorialOpen = false;
        SaveSettings();
    }
}
