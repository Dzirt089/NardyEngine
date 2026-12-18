using System.Globalization;
using Nardy.App.Services;

namespace Nardy.App.ViewModels;

/// <summary>Лобби и экран-арена (спека 16, §3–4): переходы между экранами, плашки игроков, главная кнопка по ситуации.</summary>
public sealed partial class MainViewModel
{
    private const string HumanPlatePrefix = "Вы · ";
    private const string OpponentPlatePrefix = "Соперник · ";
    private const string PipPrefix = "Пипсы: ";
    private const string RollActionText = "Бросить кубики";
    private const string NewGameActionText = "Новая партия";
    private const string EndTurnActionText = "Закончить ход";

    private bool _isLobbyOpen;
    private bool _arenaStarted;
    private DelegateCommand? _playCommand;
    private DelegateCommand? _continueCommand;
    private DelegateCommand? _openLobbyCommand;
    private DelegateCommand? _primaryActionCommand;

    /// <summary>Открыт стартовый экран (лобби). Пока лобби открыто, ИИ не начинает ход.</summary>
    public bool IsLobbyOpen
    {
        get => _isLobbyOpen;
        private set
        {
            if (SetProperty(ref _isLobbyOpen, value))
            {
                RefreshArena();
            }
        }
    }

    /// <summary>В лобби можно вернуться к идущей партии.</summary>
    public bool CanContinue => _isLobbyOpen && _arenaStarted && !IsGameOver;

    /// <summary>Команда «Играть»: новая партия с выбранными настройками, переход на арену.</summary>
    public DelegateCommand PlayCommand => _playCommand ??= new DelegateCommand(_ => Play());

    /// <summary>Команда «Продолжить партию»: возврат на арену без новой партии.</summary>
    public DelegateCommand ContinueCommand => _continueCommand ??= new DelegateCommand(_ => Continue(), _ => CanContinue);

    /// <summary>Команда «В лобби».</summary>
    public DelegateCommand OpenLobbyCommand => _openLobbyCommand ??= new DelegateCommand(_ => OpenLobby());

    /// <summary>Главная кнопка по ситуации: бросок кубиков, «Закончить ход» или новая партия.</summary>
    public DelegateCommand PrimaryActionCommand => _primaryActionCommand ??= new DelegateCommand(_ => RunPrimaryAction(), _ => HasPrimaryAction);

    /// <summary>Главная кнопка сейчас нужна: можно бросить кубики, подтвердить ход или партия окончена.</summary>
    public bool HasPrimaryAction => IsGameOver || CanEndTurn || CanRoll;

    /// <summary>Текст главной кнопки.</summary>
    public string PrimaryActionText => IsGameOver ? NewGameActionText : CanEndTurn ? EndTurnActionText : RollActionText;

    /// <summary>Заголовок плашки человека, например «Вы · Белые».</summary>
    public string HumanPlateTitle => HumanPlatePrefix + ColorTitles[_human];

    /// <summary>Заголовок плашки соперника, например «Соперник · Чёрные».</summary>
    public string OpponentPlateTitle => OpponentPlatePrefix + ColorTitles[_ai];

    /// <summary>Пипсы человека для плашки.</summary>
    public string HumanPipText => PipText(_human);

    /// <summary>Пипсы соперника для плашки.</summary>
    public string OpponentPipText => PipText(_ai);

    /// <summary>Человек играет Белыми: плашки рисуют шашки нужного цвета.</summary>
    public bool IsHumanWhite => _human == PlayerColor.White;

    /// <summary>Сейчас ход человека: его плашка подсвечена.</summary>
    public bool IsHumanTurnActive => !IsGameOver && (IsHumanTurn || _awaitingEndTurn);

    /// <summary>Сейчас ход соперника: его плашка подсвечена.</summary>
    public bool IsOpponentTurnActive => !IsGameOver && !IsHumanTurn && !_awaitingEndTurn;

    /// <summary>Показывает лобби (при запуске приложения и по иконке «В лобби»).</summary>
    public void OpenLobby() => IsLobbyOpen = true;

    private void Play()
    {
        _arenaStarted = true;
        IsLobbyOpen = false;
        NewGame();
    }

    private void Continue()
    {
        if (!CanContinue)
        {
            return;
        }

        IsLobbyOpen = false;
        Start();
    }

    private void RunPrimaryAction()
    {
        if (IsGameOver)
        {
            NewGame();
        }
        else if (CanEndTurn)
        {
            EndTurn();
        }
        else
        {
            Roll();
        }
    }

    private string PipText(PlayerColor color) =>
        PipPrefix + GameStatistics.PipCount(_game.Board, color, SelectedVariant.Variant).ToString(CultureInfo.CurrentCulture);

    private void RefreshArena()
    {
        _continueCommand?.RaiseCanExecuteChanged();
        _primaryActionCommand?.RaiseCanExecuteChanged();
        OnPropertyChanged(nameof(CanContinue));
        OnPropertyChanged(nameof(HasPrimaryAction));
        OnPropertyChanged(nameof(PrimaryActionText));
        OnPropertyChanged(nameof(HumanPlateTitle));
        OnPropertyChanged(nameof(OpponentPlateTitle));
        OnPropertyChanged(nameof(HumanPipText));
        OnPropertyChanged(nameof(OpponentPipText));
        OnPropertyChanged(nameof(IsHumanWhite));
        OnPropertyChanged(nameof(IsHumanTurnActive));
        OnPropertyChanged(nameof(IsOpponentTurnActive));
        RefreshTurn();
    }
}
