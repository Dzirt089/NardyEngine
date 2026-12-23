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

    private AppScreen _screen = AppScreen.Arena;
    private bool _lobbyFriendMode;
    private bool _gameFriendMode;
    private DelegateCommand? _openShortAiCommand;
    private DelegateCommand? _openLongAiCommand;
    private DelegateCommand? _openFriendGameCommand;
    private DelegateCommand? _openMenuCommand;
    private DelegateCommand? _openAboutCommand;
    private DelegateCommand? _openHomeCommand;
    private DelegateCommand? _exitCommand;

    private enum AppScreen
    {
        Arena,
        Home,
        Lobby,
        NetworkLobby,
        Menu,
        About,
    }

    /// <summary>Открыт главный экран с выбором режимов.</summary>
    public bool IsHomeOpen => _screen == AppScreen.Home;

    /// <summary>Открыто меню приложения.</summary>
    public bool IsMenuOpen => _screen == AppScreen.Menu;

    /// <summary>Открыто окно «О программе».</summary>
    public bool IsAboutOpen => _screen == AppScreen.About;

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

    /// <summary>Команда перехода из меню в окно «О программе».</summary>
    public DelegateCommand OpenAboutCommand => _openAboutCommand ??= new DelegateCommand(_ => OpenAbout());

    /// <summary>Команда возврата на главный экран.</summary>
    public DelegateCommand OpenHomeCommand => _openHomeCommand ??= new DelegateCommand(_ => OpenHome());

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

        SetScreen(AppScreen.Home);
    }

    /// <summary>Показывает меню приложения.</summary>
    public void OpenMenu() => SetScreen(AppScreen.Menu);

    /// <summary>Показывает окно «О программе».</summary>
    public void OpenAbout() => SetScreen(AppScreen.About);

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

    private void SetScreen(AppScreen screen)
    {
        if (_screen == screen)
        {
            return;
        }

        _screen = screen;
        RefreshNavigation();
    }

    private void RefreshNavigation()
    {
        OnPropertyChanged(nameof(IsHomeOpen));
        OnPropertyChanged(nameof(IsMenuOpen));
        OnPropertyChanged(nameof(IsAboutOpen));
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
