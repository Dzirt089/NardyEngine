using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Nardy.App.Services;

namespace Nardy.App.ViewModels;

/// <summary>Главное окно и переходы между разделами: выбор режима, настройка партии, меню, возврат на главную (спека 24).</summary>
public sealed partial class MainViewModel
{
    private const string FriendModeTitle = "Партия с другом";
    private const string AiSetupSubtitle = "Выберите уровень соперника и нажмите «Играть».";
    private const string FriendSetupSubtitle = "Играйте вдвоём на одном устройстве: Белые и Чёрные ходят по очереди.";
    private const string TitleSuffix = " с ИИ";

    private readonly List<AppScreen> _screenHistory = [];
    private AppScreen _screen = AppScreen.Arena;
    private bool _lobbyFriendMode;
    private bool _gameFriendMode;
    private DelegateCommand? _openShortAiCommand;
    private DelegateCommand? _openLongAiCommand;
    private DelegateCommand? _openFriendGameCommand;
    private DelegateCommand? _openMenuCommand;
    private DelegateCommand? _openAboutCommand;
    private DelegateCommand? _openStatsCommand;
    private DelegateCommand? _openHomeCommand;
    private DelegateCommand? _goBackCommand;
    private DelegateCommand? _exitCommand;

    private enum AppScreen
    {
        Arena,
        Home,
        Lobby,
        NetworkLobby,
        Menu,
        About,
        Stats,
    }

    /// <summary>Открыт главный экран с выбором режимов.</summary>
    public bool IsHomeOpen => _screen == AppScreen.Home;

    /// <summary>Открыто меню приложения.</summary>
    public bool IsMenuOpen => _screen == AppScreen.Menu;

    /// <summary>Открыто окно «О программе».</summary>
    public bool IsAboutOpen => _screen == AppScreen.About;

    /// <summary>Открыт экран подробной статистики.</summary>
    public bool IsStatsOpen => _screen == AppScreen.Stats;

    /// <summary>Открыта арена идущей партии.</summary>
    public bool IsArenaOpen => _screen == AppScreen.Arena;

    /// <summary>В настройке выбран режим «Партия с другом».</summary>
    public bool IsFriendSetup => _lobbyFriendMode;

    /// <summary>В настройке выбран режим игры с ИИ.</summary>
    public bool IsAiSetup => !_lobbyFriendMode;

    /// <summary>Текущая подготовленная партия идёт с другом на одном устройстве.</summary>
    public bool IsFriendGame => _gameFriendMode;

    /// <summary>Текущая партия идёт с ИИ (не hot-seat и не сетевая).</summary>
    public bool IsAiMode => !_gameFriendMode && !IsNetworkGame;

    /// <summary>Заголовок экрана настройки: выбранный режим.</summary>
    public string SetupTitle => _lobbyFriendMode ? FriendModeTitle : VariantTitles[SelectedVariant.Variant] + TitleSuffix;

    /// <summary>Подзаголовок экрана настройки: как выбирается партия.</summary>
    public string SetupSubtitle => _lobbyFriendMode ? FriendSetupSubtitle : AiSetupSubtitle;

    /// <summary>Выход доступен только в настольном приложении.</summary>
    public bool CanExit => Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime;

    /// <summary>Команда карточки «Короткие нарды с ИИ»: выбор коротких нард и переход к настройке партии.</summary>
    public DelegateCommand OpenShortAiCommand => _openShortAiCommand ??= new DelegateCommand(_ => OpenAiSetup(NardyVariant.Short));

    /// <summary>Команда карточки «Длинные нарды с ИИ»: выбор длинных нард и переход к настройке партии.</summary>
    public DelegateCommand OpenLongAiCommand => _openLongAiCommand ??= new DelegateCommand(_ => OpenAiSetup(NardyVariant.Long));

    /// <summary>Команда карточки «Партия с другом»: настройка локальной партии на одном устройстве.</summary>
    public DelegateCommand OpenFriendGameCommand => _openFriendGameCommand ??= new DelegateCommand(_ => OpenFriendSetup());

    /// <summary>Команда карточки «Меню».</summary>
    public DelegateCommand OpenMenuCommand => _openMenuCommand ??= new DelegateCommand(_ => OpenMenu());

    /// <summary>Команда открытия окна «О программе».</summary>
    public DelegateCommand OpenAboutCommand => _openAboutCommand ??= new DelegateCommand(_ => OpenAbout());

    /// <summary>Команда открытия экрана подробной статистики.</summary>
    public DelegateCommand OpenStatsCommand => _openStatsCommand ??= new DelegateCommand(_ => OpenStats());

    /// <summary>Команда возврата на главный экран.</summary>
    public DelegateCommand OpenHomeCommand => _openHomeCommand ??= new DelegateCommand(_ => OpenHome());

    /// <summary>Команда возврата в предыдущее окно (кнопка «Назад»).</summary>
    public DelegateCommand GoBackCommand => _goBackCommand ??= new DelegateCommand(_ => GoBack());

    /// <summary>Команда «Выход» в меню (только для настольного приложения).</summary>
    public DelegateCommand ExitCommand => _exitCommand ??= new DelegateCommand(_ => Exit(), _ => CanExit);

    /// <summary>Показывает главный экран с выбором режимов; активная сетевая сессия закрывается.</summary>
    public void OpenHome()
    {
        _network.StopWatching();
        if (IsNetworkGame || IsNetworkLobbyOpen || _network.IsHosting || _network.IsGuestConnected)
        {
            ResetNetworkSessionLocally();
            _ = LeaveNetworkSafelyAsync();
        }

        _screenHistory.Clear();
        SetScreen(AppScreen.Home, recordHistory: false);
    }

    /// <summary>Показывает меню приложения.</summary>
    public void OpenMenu() => SetScreen(AppScreen.Menu);

    /// <summary>Показывает окно «О программе».</summary>
    public void OpenAbout() => SetScreen(AppScreen.About);

    /// <summary>Показывает экран подробной статистики.</summary>
    public void OpenStats() => SetScreen(AppScreen.Stats);

    /// <summary>
    /// Возвращает в предыдущее окно по истории переходов (кнопка «Назад»). На главном экране возвращает
    /// <see langword="false"/> — тогда система обрабатывает «Назад» как обычно (сворачивание приложения).
    /// </summary>
    /// <returns><see langword="true"/>, если переход назад был выполнен.</returns>
    public bool GoBack()
    {
        if (_screen != AppScreen.Home && _screenHistory.Count == 0)
        {
            SetScreen(AppScreen.Home, recordHistory: false);
            return true;
        }

        if (_screenHistory.Count == 0)
        {
            return false;
        }

        var previous = _screenHistory[^1];
        _screenHistory.RemoveAt(_screenHistory.Count - 1);
        if (_screen == AppScreen.Arena && IsNetworkGame)
        {
            // Сетевая партия не продолжается после выхода с арены: закрываем сессию и возвращаемся в лобби.
            _screenHistory.Clear();
            BackFromNetworkLobby();
            _screenHistory.Clear();
            return true;
        }

        SetScreen(previous, recordHistory: false);
        return true;
    }

    private void OpenAiSetup(NardyVariant variant)
    {
        _lobbyFriendMode = false;
        SelectedVariant = Variants.First(option => option.Variant == variant);
        RefreshLobbyMode();
        OpenLobby();
    }

    private void OpenFriendSetup()
    {
        _lobbyFriendMode = true;
        RefreshLobbyMode();
        OpenLobby();
    }

    private void SetScreen(AppScreen screen) => SetScreen(screen, recordHistory: true);

    private void SetScreen(AppScreen screen, bool recordHistory)
    {
        if (_screen == screen)
        {
            return;
        }

        if (recordHistory && (_screenHistory.Count == 0 || _screenHistory[^1] != _screen))
        {
            _screenHistory.Add(_screen);
        }

        _screen = screen;
        RefreshNavigation();
    }

    private void RefreshNavigation()
    {
        OnPropertyChanged(nameof(IsHomeOpen));
        OnPropertyChanged(nameof(IsMenuOpen));
        OnPropertyChanged(nameof(IsAboutOpen));
        OnPropertyChanged(nameof(IsStatsOpen));
        OnPropertyChanged(nameof(IsArenaOpen));
        OnPropertyChanged(nameof(IsLobbyOpen));
        OnPropertyChanged(nameof(IsNetworkLobbyOpen));
        RefreshArena();
    }

    private void RefreshLobbyMode()
    {
        OnPropertyChanged(nameof(IsFriendSetup));
        OnPropertyChanged(nameof(IsAiSetup));
        OnPropertyChanged(nameof(SetupTitle));
        OnPropertyChanged(nameof(SetupSubtitle));
    }

    private void Exit()
    {
        _network.StopWatching();
        _ = LeaveNetworkSafelyAsync();
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.Shutdown();
        }
    }
}
