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

    private bool _arenaStarted;
    private bool _sheetOpen;
    private DelegateCommand? _playCommand;
    private DelegateCommand? _continueCommand;
    private DelegateCommand? _openLobbyCommand;
    private DelegateCommand? _primaryActionCommand;

    /// <summary>Открыт экран настройки партии (лобби). Пока он открыт, ИИ не начинает ход.</summary>
    public bool IsLobbyOpen => _screen == AppScreen.Lobby;

    /// <summary>В настройке можно вернуться к идущей партии.</summary>
    public bool CanContinue => IsLobbyOpen && _arenaStarted && !IsGameOver;

    /// <summary>Открыта шторка «Настройки» или «Подробности». На Android в этом состоянии арена временно вертикальная.</summary>
    public bool IsSheetOpen => _sheetOpen;

    /// <summary>Сообщает об открытии или закрытии шторки настроек/подробностей.</summary>
    /// <param name="open"><see langword="true"/> — шторка открыта.</param>
    public void SetSheetOpen(bool open)
    {
        if (_sheetOpen == open)
        {
            return;
        }

        _sheetOpen = open;
        OnPropertyChanged(nameof(IsSheetOpen));
    }

    /// <summary>Команда «Играть»: новая партия с выбранными настройками, переход на арену.</summary>
    public DelegateCommand PlayCommand => _playCommand ??= new DelegateCommand(_ => Play());

    /// <summary>Команда «Продолжить партию»: возврат на арену без новой партии.</summary>
    public DelegateCommand ContinueCommand => _continueCommand ??= new DelegateCommand(_ => Continue(), _ => CanContinue);

    /// <summary>Команда «В лобби».</summary>
    public DelegateCommand OpenLobbyCommand => _openLobbyCommand ??= new DelegateCommand(_ => OpenLobby());

    /// <summary>Главная кнопка по ситуации: бросок кубиков, «Закончить ход» или новая партия.</summary>
    public DelegateCommand PrimaryActionCommand => _primaryActionCommand ??= new DelegateCommand(_ => RunPrimaryAction(), _ => HasPrimaryAction);

    /// <summary>Главная кнопка сейчас нужна: можно бросить кубики, подтвердить ход или партия окончена.</summary>
    public bool HasPrimaryAction => (IsGameOver && CanStartNewGame) || CanEndTurn || CanRoll;

    /// <summary>
    /// Можно запустить новую партию из текущего экрана: в локальных режимах всегда, в сетевой партии — только
    /// ведущему при живом соединении (гость ждёт новую партию от ведущего).
    /// </summary>
    public bool CanStartNewGame => !IsNetworkGame || (IsNetworkHost && !_networkDisconnected);

    /// <summary>Текст главной кнопки.</summary>
    public string PrimaryActionText => IsGameOver ? NewGameActionText : CanEndTurn ? EndTurnActionText : RollActionText;

    /// <summary>Заголовок плашки человека, например «Вы · Белые»; в партии с другом — «Белые».</summary>
    public string HumanPlateTitle => IsFriendGame ? ColorTitles[PlayerColor.White] : HumanPlatePrefix + ColorTitles[_human];

    /// <summary>Заголовок плашки соперника, например «Соперник · Чёрные»; в партии с другом — «Чёрные».</summary>
    public string OpponentPlateTitle => IsFriendGame ? ColorTitles[PlayerColor.Black] : OpponentPlatePrefix + ColorTitles[_ai];

    /// <summary>Пипсы человека для плашки.</summary>
    public string HumanPipText => PipText(IsFriendGame ? PlayerColor.White : _human);

    /// <summary>Пипсы соперника для плашки.</summary>
    public string OpponentPipText => PipText(IsFriendGame ? PlayerColor.Black : _ai);

    /// <summary>Человек играет Белыми: плашки рисуют шашки нужного цвета.</summary>
    public bool IsHumanWhite => IsFriendGame || _human == PlayerColor.White;

    /// <summary>Сейчас ход человека (в партии с другом — Белых): его плашка подсвечена.</summary>
    public bool IsHumanTurnActive => !IsGameOver && (IsFriendGame
        ? ActiveFriendColor == PlayerColor.White
        : IsNetworkGame
            ? IsHumanTurn || (_awaitingEndTurn && _turnActor == _human)
            : IsHumanTurn || _awaitingEndTurn);

    /// <summary>Сейчас ход соперника (в партии с другом — Чёрных): его плашка подсвечена.</summary>
    public bool IsOpponentTurnActive => !IsGameOver && (IsFriendGame
        ? ActiveFriendColor == PlayerColor.Black
        : IsNetworkGame
            ? !IsHumanTurn && !(_awaitingEndTurn && _turnActor == _human)
            : !IsHumanTurn && !_awaitingEndTurn);

    /// <summary>Подпись первой линии графика пипсов и первой плашки итога.</summary>
    public string FirstPlayerLegend => IsFriendGame ? "Белые" : "вы";

    /// <summary>Подпись второй линии графика пипсов и второй плашки итога.</summary>
    public string SecondPlayerLegend => IsFriendGame ? "Чёрные" : "соперник";

    /// <summary>Показывает экран настройки партии для выбранного режима и варианта.</summary>
    public void OpenLobby() => SetScreen(AppScreen.Lobby);

    private void Play()
    {
        _gameFriendMode = _lobbyFriendMode;
        _arenaStarted = true;
        SetScreen(AppScreen.Arena);
        OnPropertyChanged(nameof(IsFriendGame));
        OnPropertyChanged(nameof(IsAiMode));
        NewGame();
    }

    private void Continue()
    {
        if (!CanContinue)
        {
            return;
        }

        SetScreen(AppScreen.Arena);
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
        OnPropertyChanged(nameof(CanStartNewGame));
        OnPropertyChanged(nameof(HasPrimaryAction));
        OnPropertyChanged(nameof(PrimaryActionText));
        OnPropertyChanged(nameof(HumanPlateTitle));
        OnPropertyChanged(nameof(OpponentPlateTitle));
        OnPropertyChanged(nameof(HumanPipText));
        OnPropertyChanged(nameof(OpponentPipText));
        OnPropertyChanged(nameof(IsHumanWhite));
        OnPropertyChanged(nameof(IsHumanTurnActive));
        OnPropertyChanged(nameof(IsOpponentTurnActive));
        OnPropertyChanged(nameof(FirstPlayerLegend));
        OnPropertyChanged(nameof(SecondPlayerLegend));
        OnPropertyChanged(nameof(IsFriendGame));
        OnPropertyChanged(nameof(IsAiMode));
        RefreshTurn();
    }
}
