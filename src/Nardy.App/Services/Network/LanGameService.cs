namespace Nardy.App.Services.Network;

/// <summary>Информация о созданной комнате для экрана ожидания ведущего.</summary>
/// <param name="RoomCode">Код комнаты.</param>
/// <param name="Address">Локальный IPv4-адрес ведущего.</param>
/// <param name="TcpPort">TCP-порт.</param>
/// <param name="Variant">Имя варианта нард.</param>
public sealed record NetworkHostInfo(string RoomCode, string Address, int TcpPort, string Variant);

/// <summary>Шов сетевого сервиса для модели представления и тестов.</summary>
public interface ILanGameService : IAsyncDisposable
{
    /// <summary>Гость запросил подключение (имя гостя).</summary>
    event Action<string>? JoinRequested;

    /// <summary>Гость попросил применить ход.</summary>
    event Action<IReadOnlyList<NetworkMove>>? MoveRequested;

    /// <summary>Гость попросил завершить ход.</summary>
    event Action? EndTurnRequested;

    /// <summary>Гость попросил отменить последний шаг хода.</summary>
    event Action? UndoRequested;

    /// <summary>Гость получил снимок состояния.</summary>
    event Action<NetworkGameSnapshot>? StateReceived;

    /// <summary>Ведущий отклонил запрос гостя.</summary>
    event Action<string>? RequestRejected;

    /// <summary>Связь с соперником потеряна.</summary>
    event Action<string>? Disconnected;

    /// <summary>Список найденных комнат изменился.</summary>
    event Action? RoomsChanged;

    /// <summary>Текущий список комнат.</summary>
    IReadOnlyList<RoomInfo> Rooms { get; }

    /// <summary>Ведущий создал комнату.</summary>
    bool IsHosting { get; }

    /// <summary>Информация о своей комнате или <see langword="null"/>.</summary>
    NetworkHostInfo? HostInfo { get; }

    /// <summary>Имя гостя, ожидающего подтверждения ведущего.</summary>
    string? PendingGuestName { get; }

    /// <summary>Есть активное подключение гостя к комнате.</summary>
    bool IsGuestConnected { get; }

    /// <summary>Начинает слушать объявления комнат.</summary>
    void StartWatching();

    /// <summary>Прекращает слушать объявления комнат.</summary>
    void StopWatching();

    /// <summary>Создаёт комнату.</summary>
    /// <param name="variant">Имя варианта нард.</param>
    /// <param name="hostName">Имя ведущего.</param>
    /// <param name="cancellationToken">Отмена.</param>
    /// <returns>Успех или отказ.</returns>
    Task<Result> StartHostingAsync(string variant, string hostName, CancellationToken cancellationToken = default);

    /// <summary>Принимает ожидающего гостя и отправляет стартовый снимок.</summary>
    /// <param name="snapshot">Снимок.</param>
    /// <param name="cancellationToken">Отмена.</param>
    /// <returns>Успех или отказ.</returns>
    Task<Result> AcceptGuestAsync(NetworkGameSnapshot snapshot, CancellationToken cancellationToken = default);

    /// <summary>Отклоняет ожидающего гостя.</summary>
    /// <param name="error">Причина.</param>
    /// <param name="cancellationToken">Отмена.</param>
    /// <returns>Успех или отказ.</returns>
    Task<Result> RejectGuestAsync(string error, CancellationToken cancellationToken = default);

    /// <summary>Подключается к комнате.</summary>
    /// <param name="address">Адрес ведущего.</param>
    /// <param name="port">Порт.</param>
    /// <param name="roomCode">Код комнаты.</param>
    /// <param name="guestName">Имя гостя.</param>
    /// <param name="cancellationToken">Отмена.</param>
    /// <returns>Стартовый снимок или отказ.</returns>
    Task<Result<NetworkGameSnapshot>> JoinAsync(string address, int port, string roomCode, string guestName, CancellationToken cancellationToken = default);

    /// <summary>Отправляет гостю снимок состояния.</summary>
    /// <param name="snapshot">Снимок.</param>
    /// <param name="cancellationToken">Отмена.</param>
    /// <returns>Успех или отказ.</returns>
    Task<Result> SendStateAsync(NetworkGameSnapshot snapshot, CancellationToken cancellationToken = default);

    /// <summary>Отклоняет запрос гостя.</summary>
    /// <param name="error">Причина.</param>
    /// <param name="cancellationToken">Отмена.</param>
    /// <returns>Успех или отказ.</returns>
    Task<Result> SendRequestRejectedAsync(string error, CancellationToken cancellationToken = default);

    /// <summary>Отправляет запрос хода ведущему.</summary>
    /// <param name="moves">Шаги хода.</param>
    /// <param name="cancellationToken">Отмена.</param>
    /// <returns>Успех или отказ.</returns>
    Task<Result> SendMoveRequestAsync(IReadOnlyList<NetworkMove> moves, CancellationToken cancellationToken = default);

    /// <summary>Отправляет запрос завершения хода ведущему.</summary>
    /// <param name="cancellationToken">Отмена.</param>
    /// <returns>Успех или отказ.</returns>
    Task<Result> SendEndTurnRequestAsync(CancellationToken cancellationToken = default);

    /// <summary>Отправляет запрос отмены последнего шага хода ведущему.</summary>
    /// <param name="cancellationToken">Отмена.</param>
    /// <returns>Успех или отказ.</returns>
    Task<Result> SendUndoRequestAsync(CancellationToken cancellationToken = default);

    /// <summary>Закрывает соединение и комнату, не останавливая наблюдение за комнатами.</summary>
    /// <returns>Задача.</returns>
    Task LeaveAsync();
}

/// <summary>Реальная реализация локального сервиса поверх UDP-наблюдателя и TCP-хоста/клиента.</summary>
public sealed class LanGameService : ILanGameService, IDisposable
{
    private readonly TimeProvider _time;
    private readonly Microsoft.Extensions.Logging.ILogger<LanGameService> _logger;
    private readonly Nardy.App.Services.ILocalAddressProvider _localAddresses;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private RoomWatcher? _watcher;
    private LanGameHost? _host;
    private LanGameClient? _client;

    /// <summary>Создаёт сервис.</summary>
    /// <param name="time">Часы.</param>
    /// <param name="logger">Журнал.</param>
    /// <param name="localAddresses">Локальный адрес для подсказки гостю; по умолчанию выбирается по интерфейсам.</param>
    public LanGameService(TimeProvider time, Microsoft.Extensions.Logging.ILogger<LanGameService> logger, Nardy.App.Services.ILocalAddressProvider? localAddresses = null)
    {
        _time = time;
        _logger = logger;
        _localAddresses = localAddresses ?? new Nardy.App.Services.DefaultLocalAddressProvider();
    }

    /// <inheritdoc />
    public event Action<string>? JoinRequested;

    /// <inheritdoc />
    public event Action<IReadOnlyList<NetworkMove>>? MoveRequested;

    /// <inheritdoc />
    public event Action? EndTurnRequested;

    /// <inheritdoc />
    public event Action? UndoRequested;

    /// <inheritdoc />
    public event Action<NetworkGameSnapshot>? StateReceived;

    /// <inheritdoc />
    public event Action<string>? RequestRejected;

    /// <inheritdoc />
    public event Action<string>? Disconnected;

    /// <inheritdoc />
    public event Action? RoomsChanged;

    /// <inheritdoc />
    public IReadOnlyList<RoomInfo> Rooms => _watcher?.Rooms ?? Array.Empty<RoomInfo>();

    /// <inheritdoc />
    public bool IsHosting => _host is not null;

    /// <inheritdoc />
    public NetworkHostInfo? HostInfo { get; private set; }

    /// <inheritdoc />
    public string? PendingGuestName => _host?.PendingGuestName;

    /// <inheritdoc />
    public bool IsGuestConnected => _host?.HasConnectedGuest ?? false;

    /// <inheritdoc />
    public void StartWatching()
    {
        if (_watcher is not null)
        {
            return;
        }

        var watcher = new RoomWatcher(NetworkOptions.DiscoveryPort, _time);
        watcher.RoomsChanged += OnRoomsChanged;
        try
        {
            watcher.Start();
            _watcher = watcher;
        }
        catch (System.Net.Sockets.SocketException ex)
        {
            watcher.RoomsChanged -= OnRoomsChanged;
            NetworkLog.NetworkFailed(_logger, ex.Message);
        }
    }

    /// <inheritdoc />
    public void StopWatching()
    {
        var watcher = _watcher;
        _watcher = null;
        if (watcher is null)
        {
            return;
        }

        watcher.RoomsChanged -= OnRoomsChanged;
        _ = watcher.DisposeAsync().AsTask();
    }

    /// <inheritdoc />
    public async Task<Result> StartHostingAsync(string variant, string hostName, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_host is not null)
            {
                return Result.Fail("Комната уже создана.");
            }

            var host = new LanGameHost(variant, hostName, time: _time, hostAddress: _localAddresses.GetLocalAddress());
            host.JoinRequested += OnJoinRequested;
            host.MoveRequested += OnMoveRequested;
            host.EndTurnRequested += OnEndTurnRequested;
            host.UndoRequested += OnUndoRequested;
            host.Disconnected += OnDisconnected;
            var started = await host.StartAsync(NetworkOptions.DefaultTcpPort, cancellationToken).ConfigureAwait(false);
            if (started.IsFailure)
            {
                await host.DisposeAsync().ConfigureAwait(false);
                return started;
            }

            _host = host;
            HostInfo = new NetworkHostInfo(host.RoomCode, _localAddresses.GetLocalAddress(), host.TcpPort, variant);
            return Result.Ok();
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task<Result> AcceptGuestAsync(NetworkGameSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        var host = _host;
        if (host is null)
        {
            return Result.Fail("Комната не создана.");
        }

        return await host.AcceptGuestAsync(snapshot, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<Result> RejectGuestAsync(string error, CancellationToken cancellationToken = default)
    {
        var host = _host;
        return host is null ? Result.Fail("Комната не создана.") : await host.RejectGuestAsync(error, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<Result<NetworkGameSnapshot>> JoinAsync(
        string address,
        int port,
        string roomCode,
        string guestName,
        CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_client is not null)
            {
                return Result<NetworkGameSnapshot>.Fail("Вы уже подключаетесь к комнате.");
            }

            var client = new LanGameClient(_time);
            client.StateReceived += OnStateReceived;
            client.RequestRejected += OnRequestRejected;
            client.Disconnected += OnDisconnected;
            var joined = await client.JoinAsync(address, port, roomCode, guestName, cancellationToken).ConfigureAwait(false);
            if (joined.IsFailure)
            {
                await client.DisposeAsync().ConfigureAwait(false);
                return joined;
            }

            _client = client;
            return joined;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task<Result> SendStateAsync(NetworkGameSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        var host = _host;
        return host is null ? Result.Fail("Комната не создана.") : await host.SendStateAsync(snapshot, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<Result> SendRequestRejectedAsync(string error, CancellationToken cancellationToken = default)
    {
        var host = _host;
        return host is null ? Result.Fail("Комната не создана.") : await host.SendRequestRejectedAsync(error, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<Result> SendMoveRequestAsync(IReadOnlyList<NetworkMove> moves, CancellationToken cancellationToken = default)
    {
        var client = _client;
        return client is null ? Result.Fail("Нет подключения к комнате.") : await client.SendMoveRequestAsync(moves, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<Result> SendEndTurnRequestAsync(CancellationToken cancellationToken = default)
    {
        var client = _client;
        return client is null ? Result.Fail("Нет подключения к комнате.") : await client.SendEndTurnRequestAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<Result> SendUndoRequestAsync(CancellationToken cancellationToken = default)
    {
        var client = _client;
        return client is null ? Result.Fail("Нет подключения к комнате.") : await client.SendUndoRequestAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task LeaveAsync()
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            var client = _client;
            _client = null;
            if (client is not null)
            {
                client.StateReceived -= OnStateReceived;
                client.RequestRejected -= OnRequestRejected;
                client.Disconnected -= OnDisconnected;
                await client.DisposeAsync().ConfigureAwait(false);
            }

            var host = _host;
            _host = null;
            HostInfo = null;
            if (host is not null)
            {
                host.JoinRequested -= OnJoinRequested;
                host.MoveRequested -= OnMoveRequested;
                host.EndTurnRequested -= OnEndTurnRequested;
                host.UndoRequested -= OnUndoRequested;
                host.Disconnected -= OnDisconnected;
                await host.DisposeAsync().ConfigureAwait(false);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await ReleaseAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Синхронное закрытие для контейнера зависимостей: DI освобождает singletons синхронно,
    /// а сервис останавливает фоновые циклы только асинхронно.
    /// </summary>
    public void Dispose()
    {
        ReleaseAsync().GetAwaiter().GetResult();
    }

    private async Task ReleaseAsync()
    {
        StopWatching();
        await LeaveAsync().ConfigureAwait(false);
        _gate.Dispose();
    }

    private void OnJoinRequested(string guestName) => JoinRequested?.Invoke(guestName);

    private void OnMoveRequested(IReadOnlyList<NetworkMove> moves) => MoveRequested?.Invoke(moves);

    private void OnEndTurnRequested() => EndTurnRequested?.Invoke();

    private void OnUndoRequested() => UndoRequested?.Invoke();

    private void OnStateReceived(NetworkGameSnapshot state) => StateReceived?.Invoke(state);

    private void OnRequestRejected(string error) => RequestRejected?.Invoke(error);

    private void OnDisconnected(string reason) => Disconnected?.Invoke(reason);

    private void OnRoomsChanged() => RoomsChanged?.Invoke();
}
