using System.Globalization;
using Nardy.App.Services;
using Nardy.App.Services.Network;

namespace Nardy.App.ViewModels;

/// <summary>Экран локальной игры по Wi-Fi: создание комнаты, список найденных комнат и ручное подключение.</summary>
public sealed partial class MainViewModel
{
    private const string NetworkTitle = "Игра по Wi-Fi";
    private const string NetworkIntroText = "Создайте комнату или выберите найденную. Устройства должны быть в одной Wi-Fi сети.";
    private const string NetworkWaitingGuestText = "Ожидание соперника…";
    private const string NetworkClosedText = "Комната закрыта.";

    private readonly ILanGameService _network;
    private readonly IPlayerNameProvider _playerNames;
    private IReadOnlyList<RoomInfo> _networkRooms = Array.Empty<RoomInfo>();
    private RoomInfo? _selectedNetworkRoom;
    private string _manualAddress = string.Empty;
    private string _manualPortText = NetworkOptions.DefaultTcpPort.ToString(CultureInfo.InvariantCulture);
    private string _manualRoomCode = string.Empty;
    private bool _isNetworkBusy;
    private bool _isNetworkJoining;
    private bool _isNetworkJoinRequestVisible;
    private string _pendingGuestName = string.Empty;
    private string _networkStatusText = NetworkIntroText;
    private string _networkErrorText = string.Empty;
    private DelegateCommand? _openNetworkLobbyCommand;
    private DelegateCommand? _backFromNetworkCommand;
    private DelegateCommand? _createRoomCommand;
    private DelegateCommand? _cancelHostCommand;
    private DelegateCommand? _acceptGuestCommand;
    private DelegateCommand? _rejectGuestCommand;
    private DelegateCommand? _joinRoomCommand;
    private DelegateCommand? _joinManualCommand;

    /// <summary>Открыт экран игры по Wi-Fi.</summary>
    public bool IsNetworkLobbyOpen => _screen == AppScreen.NetworkLobby;

    /// <summary>Открыть экран игры по Wi-Fi из лобби партии с другом.</summary>
    public DelegateCommand OpenNetworkLobbyCommand => _openNetworkLobbyCommand ??= new DelegateCommand(_ => OpenNetworkLobby());

    /// <summary>Вернуться из экрана Wi-Fi в лобби партии с другом.</summary>
    public DelegateCommand BackFromNetworkCommand => _backFromNetworkCommand ??= new DelegateCommand(_ => BackFromNetworkLobby());

    /// <summary>Создать комнату.</summary>
    public DelegateCommand CreateRoomCommand => _createRoomCommand ??= new DelegateCommand(_ => _ = CreateRoomAsync(), _ => CanCreateRoom);

    /// <summary>Закрыть созданную комнату.</summary>
    public DelegateCommand CancelHostCommand => _cancelHostCommand ??= new DelegateCommand(_ => _ = CancelHostAsync(), _ => IsNetworkHosting);

    /// <summary>Принять запросившего подключение гостя.</summary>
    public DelegateCommand AcceptGuestCommand => _acceptGuestCommand ??= new DelegateCommand(_ => _ = AcceptGuestAsync(), _ => CanAcceptGuest);

    /// <summary>Отклонить запрос гостя.</summary>
    public DelegateCommand RejectGuestCommand => _rejectGuestCommand ??= new DelegateCommand(_ => _ = RejectGuestAsync(), _ => IsNetworkJoinRequestVisible);

    /// <summary>Подключиться к выбранной комнате из списка.</summary>
    public DelegateCommand JoinRoomCommand => _joinRoomCommand ??= new DelegateCommand(_ => _ = JoinSelectedRoomAsync(), _ => CanJoinRoom);

    /// <summary>Подключиться по адресу, порту и коду комнаты.</summary>
    public DelegateCommand JoinManualCommand => _joinManualCommand ??= new DelegateCommand(_ => _ = JoinManualAsync(), _ => CanJoinManual);

    /// <summary>Заголовок экрана сети.</summary>
    public string NetworkTitleText => NetworkTitle;

    /// <summary>Описание экрана сети.</summary>
    public string NetworkIntro => NetworkIntroText;

    /// <summary>Найденные комнаты.</summary>
    public IReadOnlyList<RoomInfo> NetworkRooms => _networkRooms;

    /// <summary>Есть ли найденные комнаты.</summary>
    public bool HasNetworkRooms => _networkRooms.Count > 0;

    /// <summary>Выбранная комната из списка.</summary>
    public RoomInfo? SelectedNetworkRoom
    {
        get => _selectedNetworkRoom;
        set
        {
            if (SetProperty(ref _selectedNetworkRoom, value))
            {
                RefreshNetworkLobby();
            }
        }
    }

    /// <summary>Адрес ведущего для ручного подключения.</summary>
    public string ManualAddress
    {
        get => _manualAddress;
        set => SetProperty(ref _manualAddress, value ?? string.Empty);
    }

    /// <summary>Порт ведущего для ручного подключения.</summary>
    public string ManualPortText
    {
        get => _manualPortText;
        set => SetProperty(ref _manualPortText, value ?? string.Empty);
    }

    /// <summary>Код комнаты для ручного подключения.</summary>
    public string ManualRoomCode
    {
        get => _manualRoomCode;
        set => SetProperty(ref _manualRoomCode, value ?? string.Empty);
    }

    /// <summary>Текущая комната создана (ожидание гостя или идёт партия).</summary>
    public bool IsNetworkHosting => _network.IsHosting;

    /// <summary>Код созданной комнаты.</summary>
    public string HostRoomCodeText => _network.HostInfo?.RoomCode ?? string.Empty;

    /// <summary>Адрес созданной комнаты.</summary>
    public string HostAddressText => _network.HostInfo is { } info ? $"{info.Address}:{info.TcpPort}" : string.Empty;

    /// <summary>Код комнаты для гостя/ручного ввода одной строкой.</summary>
    public string HostCodeLine => _network.HostInfo is { } info ? $"Код комнаты: {info.RoomCode}" : string.Empty;

    /// <summary>Адрес и порт комнаты одной строкой.</summary>
    public string HostAddressLine => _network.HostInfo is { } info ? $"Адрес: {info.Address}:{info.TcpPort}" : string.Empty;

    /// <summary>Есть запрос гостя на подключение.</summary>
    public bool IsNetworkJoinRequestVisible => _isNetworkJoinRequestVisible;

    /// <summary>Текст запроса гостя.</summary>
    public string PendingGuestText => _pendingGuestName.Length == 0 ? string.Empty : $"{_pendingGuestName} хочет подключиться.";

    /// <summary>Текущий статус экрана сети.</summary>
    public string NetworkStatusText => _networkStatusText;

    /// <summary>Ошибка сети или подключения.</summary>
    public string NetworkErrorText => _networkErrorText;

    /// <summary>Есть ошибка сети для показа.</summary>
    public bool HasNetworkError => _networkErrorText.Length > 0;

    /// <summary>Выполняется операция сети.</summary>
    public bool IsNetworkBusy => _isNetworkBusy;

    /// <summary>Идёт ожидание подтверждения ведущего.</summary>
    public bool IsNetworkJoining => _isNetworkJoining;

    /// <summary>Можно создать комнату.</summary>
    public bool CanCreateRoom => !_isNetworkBusy && !_network.IsHosting;

    /// <summary>Можно подключиться к выбранной комнате.</summary>
    public bool CanJoinRoom => !_isNetworkBusy && _selectedNetworkRoom is not null;

    /// <summary>Можно подключиться вручную.</summary>
    public bool CanJoinManual => !_isNetworkBusy;

    /// <summary>Можно принять гостя.</summary>
    public bool CanAcceptGuest => !_isNetworkBusy && _isNetworkJoinRequestVisible;

    /// <summary>Показать экран Wi-Fi и начать поиск комнат.</summary>
    public void OpenNetworkLobby()
    {
        _isNetworkBusy = false;
        _isNetworkJoining = false;
        _networkErrorText = string.Empty;
        _networkStatusText = NetworkIntroText;
        _network.StartWatching();
        RefreshNetworkRooms();
        SetScreen(AppScreen.NetworkLobby);
        RefreshNetworkLobby();
    }

    private void BackFromNetworkLobby()
    {
        if (_isNetworkBusy)
        {
            return;
        }

        _network.StopWatching();
        ResetNetworkLobby();
        _ = LeaveNetworkSafelyAsync();
        _lobbyFriendMode = true;
        RefreshLobbyMode();
        SetScreen(AppScreen.Lobby);
    }

    private async Task CreateRoomAsync()
    {
        if (!CanCreateRoom)
        {
            return;
        }

        _isNetworkBusy = true;
        _networkErrorText = string.Empty;
        _networkStatusText = "Создание комнаты…";
        RefreshNetworkLobby();
        try
        {
            var result = await _network.StartHostingAsync(SelectedVariant.Variant.Name, LocalPlayerName()).ConfigureAwait(true);
            if (result.IsFailure)
            {
                _networkErrorText = result.Error;
                _networkStatusText = "Не удалось создать комнату.";
                return;
            }

            _networkStatusText = NetworkWaitingGuestText;
        }
        catch (Exception ex)
        {
            MainViewModelLog.NetworkCleanupFailed(_logger, ex.Message);
            _networkErrorText = ex.Message;
            _networkStatusText = "Не удалось создать комнату.";
        }
        finally
        {
            _isNetworkBusy = false;
            RefreshNetworkLobby();
        }
    }

    private async Task CancelHostAsync()
    {
        if (!_network.IsHosting || _isNetworkBusy)
        {
            return;
        }

        _isNetworkBusy = true;
        RefreshNetworkLobby();
        try
        {
            await _network.LeaveAsync().ConfigureAwait(true);
            _isNetworkJoinRequestVisible = false;
            _pendingGuestName = string.Empty;
            _networkErrorText = string.Empty;
            _networkStatusText = NetworkClosedText;
        }
        catch (Exception ex)
        {
            MainViewModelLog.NetworkCleanupFailed(_logger, ex.Message);
            _networkErrorText = ex.Message;
        }
        finally
        {
            _isNetworkBusy = false;
            RefreshNetworkLobby();
        }
    }

    private async Task AcceptGuestAsync()
    {
        if (!CanAcceptGuest)
        {
            return;
        }

        _isNetworkBusy = true;
        _networkErrorText = string.Empty;
        _networkStatusText = "Запуск партии…";
        RefreshNetworkLobby();
        try
        {
            PrepareNetworkHostGame();
            var snapshot = BuildNetworkSnapshot();
            var result = await _network.AcceptGuestAsync(snapshot).ConfigureAwait(true);
            if (result.IsFailure)
            {
                CancelPreparedNetworkHost();
                _networkErrorText = result.Error;
                _networkStatusText = "Не удалось принять гостя.";
                return;
            }

            _isNetworkJoinRequestVisible = false;
            _pendingGuestName = string.Empty;
            _networkStatusText = string.Empty;
            _isNetworkBusy = false;
            SetScreen(AppScreen.Arena);
            OnPropertyChanged(nameof(IsNetworkGame));
            OnPropertyChanged(nameof(IsNetworkHost));
            OnPropertyChanged(nameof(IsNetworkGuest));
            RefreshNavigation();
            return;
        }
        catch (Exception ex)
        {
            MainViewModelLog.NetworkCleanupFailed(_logger, ex.Message);
            CancelPreparedNetworkHost();
            _networkErrorText = ex.Message;
            _networkStatusText = "Не удалось принять гостя.";
        }
        finally
        {
            _isNetworkBusy = false;
            RefreshNetworkLobby();
        }
    }

    private async Task RejectGuestAsync()
    {
        if (!_isNetworkJoinRequestVisible)
        {
            return;
        }

        _isNetworkJoinRequestVisible = false;
        _pendingGuestName = string.Empty;
        await _network.RejectGuestAsync("Ведущий отклонил подключение.").ConfigureAwait(true);
        _networkStatusText = NetworkWaitingGuestText;
        RefreshNetworkLobby();
    }

    private async Task JoinSelectedRoomAsync()
    {
        if (_selectedNetworkRoom is not { } room)
        {
            return;
        }

        await JoinCoreAsync(room.Address, room.TcpPort, room.RoomCode).ConfigureAwait(true);
    }

    private async Task JoinManualAsync()
    {
        var address = ManualAddress.Trim();
        if (address.Length == 0)
        {
            _networkErrorText = "Укажите адрес ведущего.";
            RefreshNetworkLobby();
            return;
        }

        if (!int.TryParse(ManualPortText.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var port) || port is < 1 or > 65535)
        {
            _networkErrorText = "Порт должен быть числом от 1 до 65535.";
            RefreshNetworkLobby();
            return;
        }

        var code = ManualRoomCode.Trim();
        if (code.Length == 0)
        {
            _networkErrorText = "Укажите код комнаты.";
            RefreshNetworkLobby();
            return;
        }

        await JoinCoreAsync(address, port, code).ConfigureAwait(true);
    }

    private async Task JoinCoreAsync(string address, int port, string roomCode)
    {
        if (_isNetworkBusy)
        {
            return;
        }

        _isNetworkBusy = true;
        _isNetworkJoining = true;
        _networkErrorText = string.Empty;
        _networkStatusText = "Подключение к комнате…";
        RefreshNetworkLobby();
        try
        {
            var result = await _network.JoinAsync(address, port, roomCode, LocalPlayerName()).ConfigureAwait(true);
            if (result.IsFailure)
            {
                _networkErrorText = result.Error;
                _networkStatusText = "Не удалось подключиться.";
                return;
            }

            if (!StartNetworkGuest(result.Value))
            {
                _networkErrorText = _networkErrorText.Length == 0 ? "Не удалось начать сетевую партию." : _networkErrorText;
                _networkStatusText = "Не удалось подключиться.";
                return;
            }

            _isNetworkJoining = false;
            _isNetworkBusy = false;
            _networkStatusText = string.Empty;
            _network.StopWatching();
            SetScreen(AppScreen.Arena);
            OnPropertyChanged(nameof(IsNetworkGame));
            OnPropertyChanged(nameof(IsNetworkHost));
            OnPropertyChanged(nameof(IsNetworkGuest));
            RefreshNavigation();
        }
        catch (Exception ex)
        {
            MainViewModelLog.NetworkCleanupFailed(_logger, ex.Message);
            _networkErrorText = ex.Message;
            _networkStatusText = "Не удалось подключиться.";
        }
        finally
        {
            _isNetworkBusy = false;
            _isNetworkJoining = false;
            RefreshNetworkLobby();
        }
    }

    private void OnNetworkJoinRequested(string guestName)
    {
        if (!IsNetworkLobbyOpen || !_network.IsHosting)
        {
            return;
        }

        _pendingGuestName = guestName;
        _isNetworkJoinRequestVisible = true;
        _networkStatusText = "Гость просит подключиться.";
        RefreshNetworkLobby();
    }

    private void RefreshNetworkRooms()
    {
        _networkRooms = _network.Rooms.ToList().AsReadOnly();
        if (_selectedNetworkRoom is null || !_networkRooms.Any(room => room.RoomCode == _selectedNetworkRoom.RoomCode && room.Address == _selectedNetworkRoom.Address))
        {
            _selectedNetworkRoom = _networkRooms.FirstOrDefault();
            OnPropertyChanged(nameof(SelectedNetworkRoom));
        }

        OnPropertyChanged(nameof(NetworkRooms));
        OnPropertyChanged(nameof(HasNetworkRooms));
        RefreshNetworkLobby();
    }

    private void ResetNetworkLobby()
    {
        _isNetworkBusy = false;
        _isNetworkJoining = false;
        _isNetworkJoinRequestVisible = false;
        _pendingGuestName = string.Empty;
        _networkErrorText = string.Empty;
        _networkStatusText = NetworkIntroText;
        RefreshNetworkLobby();
    }

    private void RefreshNetworkLobby()
    {
        OnPropertyChanged(nameof(IsNetworkLobbyOpen));
        OnPropertyChanged(nameof(IsNetworkHosting));
        OnPropertyChanged(nameof(HostRoomCodeText));
        OnPropertyChanged(nameof(HostAddressText));
        OnPropertyChanged(nameof(HostCodeLine));
        OnPropertyChanged(nameof(HostAddressLine));
        OnPropertyChanged(nameof(IsNetworkJoinRequestVisible));
        OnPropertyChanged(nameof(PendingGuestText));
        OnPropertyChanged(nameof(NetworkStatusText));
        OnPropertyChanged(nameof(NetworkErrorText));
        OnPropertyChanged(nameof(HasNetworkError));
        OnPropertyChanged(nameof(IsNetworkBusy));
        OnPropertyChanged(nameof(IsNetworkJoining));
        OnPropertyChanged(nameof(CanCreateRoom));
        OnPropertyChanged(nameof(CanJoinRoom));
        OnPropertyChanged(nameof(CanJoinManual));
        OnPropertyChanged(nameof(CanAcceptGuest));
        OnPropertyChanged(nameof(NetworkRooms));
        OnPropertyChanged(nameof(HasNetworkRooms));
        _createRoomCommand?.RaiseCanExecuteChanged();
        _cancelHostCommand?.RaiseCanExecuteChanged();
        _acceptGuestCommand?.RaiseCanExecuteChanged();
        _rejectGuestCommand?.RaiseCanExecuteChanged();
        _joinRoomCommand?.RaiseCanExecuteChanged();
        _joinManualCommand?.RaiseCanExecuteChanged();
    }

    private string LocalPlayerName()
    {
        var name = _playerNames.GetPlayerName();
        return string.IsNullOrWhiteSpace(name) ? "Игрок" : name.Trim();
    }

    private async Task LeaveNetworkSafelyAsync()
    {
        try
        {
            await _network.LeaveAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            MainViewModelLog.NetworkCleanupFailed(_logger, ex.Message);
        }
    }
}
