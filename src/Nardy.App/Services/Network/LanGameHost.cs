using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Nardy.App.Services.Network;

/// <summary>TCP-хост локальной партии: принимает одного гостя, рассылает снимки и получает запросы ходов.</summary>
public sealed class LanGameHost : IAsyncDisposable
{
    private readonly string _variant;
    private readonly string _hostName;
    private readonly string? _hostAddress;
    private readonly TimeProvider _time;
    private readonly ILogger<LanGameHost> _logger;
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private readonly object _gate = new();
    private readonly string _roomCode;
    private TcpListener? _listener;
    private TcpClient? _pendingClient;
    private NetworkStream? _pendingStream;
    private string? _pendingGuestName;
    private TcpClient? _client;
    private NetworkStream? _stream;
    private CancellationTokenSource? _cts;
    private Task? _acceptLoop;
    private Task? _receiveLoop;
    private Task? _heartbeatLoop;
    private RoomAnnouncer? _announcer;
    private DateTimeOffset _lastSeen;
    private int _disconnectRaised;

    /// <summary>Создаёт хост.</summary>
    /// <param name="variant">Имя варианта нард.</param>
    /// <param name="hostName">Имя ведущего.</param>
    /// <param name="roomCode">Код комнаты; по умолчанию случаен.</param>
    /// <param name="time">Часы.</param>
    /// <param name="logger">Журнал.</param>
    /// <param name="hostAddress">Адрес ведущего для объявления в локальной сети.</param>
    public LanGameHost(
        string variant,
        string hostName,
        string? roomCode = null,
        TimeProvider? time = null,
        ILogger<LanGameHost>? logger = null,
        string? hostAddress = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(variant);
        ArgumentException.ThrowIfNullOrWhiteSpace(hostName);
        _variant = variant;
        _hostName = hostName;
        _hostAddress = hostAddress;
        _roomCode = roomCode ?? NetworkOptions.GenerateRoomCode(Random.Shared);
        _time = time ?? TimeProvider.System;
        _logger = logger ?? NullLogger<LanGameHost>.Instance;
    }

    /// <summary>Гость запросил подключение (имя гостя).</summary>
    public event Action<string>? JoinRequested;

    /// <summary>Гость попросил применить шаги хода.</summary>
    public event Action<IReadOnlyList<NetworkMove>>? MoveRequested;

    /// <summary>Гость попросил завершить ход.</summary>
    public event Action? EndTurnRequested;

    /// <summary>Гость попросил отменить последний шаг хода.</summary>
    public event Action? UndoRequested;

    /// <summary>Связь с гостем потеряна или гость вышел.</summary>
    public event Action<string>? Disconnected;

    /// <summary>Код комнаты.</summary>
    public string RoomCode => _roomCode;

    /// <summary>Фактический TCP-порт после запуска.</summary>
    public int TcpPort { get; private set; }

    /// <summary>Имя варианта нард.</summary>
    public string Variant => _variant;

    /// <summary>Имя ведущего.</summary>
    public string HostName => _hostName;

    /// <summary>Имя гостя, ожидающего подтверждения, или <see langword="null"/>.</summary>
    public string? PendingGuestName
    {
        get
        {
            lock (_gate)
            {
                return _pendingGuestName;
            }
        }
    }

    /// <summary>Гость принят и соединение активно.</summary>
    public bool HasConnectedGuest
    {
        get
        {
            lock (_gate)
            {
                return _stream is not null;
            }
        }
    }

    /// <summary>Запускает TCP-слушатель и UDP-рассылку комнаты.</summary>
    /// <param name="tcpPort">Желаемый TCP-порт; при занятости берётся свободный.</param>
    /// <param name="cancellationToken">Отмена.</param>
    /// <returns>Успех или отказ.</returns>
    public async Task<Result> StartAsync(int tcpPort = NetworkOptions.DefaultTcpPort, CancellationToken cancellationToken = default)
    {
        if (_listener is not null)
        {
            return Result.Fail("Комната уже создана.");
        }

        try
        {
            TcpListener listener;
            try
            {
                listener = new TcpListener(IPAddress.Any, tcpPort);
                listener.Start();
            }
            catch (SocketException) when (tcpPort != 0)
            {
                listener = new TcpListener(IPAddress.Any, 0);
                listener.Start();
            }

            _listener = listener;
            TcpPort = ((IPEndPoint)listener.LocalEndpoint).Port;
            _cts = new CancellationTokenSource();
            _announcer = new RoomAnnouncer(
                new RoomAnnouncement
                {
                    Variant = _variant,
                    RoomCode = _roomCode,
                    HostName = _hostName,
                    HostAddress = _hostAddress,
                    TcpPort = TcpPort,
                },
                logger: null);
            _announcer.Start();
            _acceptLoop = AcceptLoopAsync(listener, _cts.Token);
            await Task.CompletedTask.ConfigureAwait(false);
            return Result.Ok();
        }
        catch (SocketException ex)
        {
            NetworkLog.NetworkFailed(_logger, ex.Message);
            return Result.Fail("Не удалось открыть комнату: " + ex.Message);
        }
    }

    /// <summary>Принимает ожидающего гостя и отправляет стартовый снимок.</summary>
    /// <param name="snapshot">Стартовый снимок партии.</param>
    /// <param name="cancellationToken">Отмена.</param>
    /// <returns>Успех или отказ.</returns>
    public async Task<Result> AcceptGuestAsync(NetworkGameSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        TcpClient? client;
        NetworkStream? stream;
        lock (_gate)
        {
            client = _pendingClient;
            stream = _pendingStream;
            _pendingClient = null;
            _pendingStream = null;
            _pendingGuestName = null;
        }

        if (client is null || stream is null)
        {
            return Result.Fail("Нет запроса на подключение.");
        }

        var sent = await WriteMessageAsync(stream, NetworkMessage.CreateJoinAccepted(snapshot), cancellationToken).ConfigureAwait(false);
        if (sent.IsFailure)
        {
            client.Dispose();
            return sent;
        }

        lock (_gate)
        {
            _client = client;
            _stream = stream;
            _lastSeen = _time.GetUtcNow();
            _disconnectRaised = 0;
        }

        if (_cts is null)
        {
            client.Dispose();
            return Result.Fail("Комната уже закрыта.");
        }

        _receiveLoop = Task.Run(() => ReceiveLoopAsync(stream, _cts.Token));
        _heartbeatLoop = Task.Run(() => HeartbeatLoopAsync(stream, _cts.Token));
        return Result.Ok();
    }

    /// <summary>Отклоняет ожидающий запрос гостя.</summary>
    /// <param name="error">Причина отказа.</param>
    /// <param name="cancellationToken">Отмена.</param>
    /// <returns>Успех или отказ.</returns>
    public async Task<Result> RejectGuestAsync(string error, CancellationToken cancellationToken = default)
    {
        TcpClient? client;
        NetworkStream? stream;
        lock (_gate)
        {
            client = _pendingClient;
            stream = _pendingStream;
            _pendingClient = null;
            _pendingStream = null;
            _pendingGuestName = null;
        }

        if (client is null || stream is null)
        {
            return Result.Ok();
        }

        try
        {
            await WriteMessageAsync(stream, NetworkMessage.CreateJoinRejected(error), cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            client.Dispose();
        }

        return Result.Ok();
    }

    /// <summary>Отправляет гостю снимок состояния.</summary>
    /// <param name="snapshot">Снимок.</param>
    /// <param name="cancellationToken">Отмена.</param>
    /// <returns>Успех или отказ.</returns>
    public Task<Result> SendStateAsync(NetworkGameSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return SendToGuestAsync(NetworkMessage.CreateStateUpdate(snapshot), cancellationToken);
    }

    /// <summary>Отклоняет запрос гостя с причиной.</summary>
    /// <param name="error">Причина.</param>
    /// <param name="cancellationToken">Отмена.</param>
    /// <returns>Успех или отказ.</returns>
    public Task<Result> SendRequestRejectedAsync(string error, CancellationToken cancellationToken = default) =>
        SendToGuestAsync(NetworkMessage.CreateRequestRejected(error), cancellationToken);

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await StopAsync().ConfigureAwait(false);
        _writeLock.Dispose();
    }

    /// <summary>Останавливает комнату и закрывает соединения.</summary>
    /// <returns>Задача остановки.</returns>
    public async Task StopAsync()
    {
        _cts?.Cancel();
        var stream = _stream;
        if (stream is not null)
        {
            try
            {
                await WriteMessageAsync(stream, NetworkMessage.CreateBye(), CancellationToken.None).ConfigureAwait(false);
            }
            catch (ObjectDisposedException)
            {
                // Соединение уже закрыто.
            }
        }

        _listener?.Stop();
        _listener = null;
        lock (_gate)
        {
            _pendingClient?.Dispose();
            _pendingClient = null;
            _pendingStream = null;
            _pendingGuestName = null;
            _client?.Dispose();
            _client = null;
            _stream = null;
        }

        if (_announcer is not null)
        {
            await _announcer.DisposeAsync().ConfigureAwait(false);
            _announcer = null;
        }

        foreach (var task in new[] { _acceptLoop, _receiveLoop, _heartbeatLoop })
        {
            if (task is null)
            {
                continue;
            }

            try
            {
                await task.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // Штатная остановка.
            }
        }

        _acceptLoop = null;
        _receiveLoop = null;
        _heartbeatLoop = null;
        _cts?.Dispose();
        _cts = null;
    }

    private async Task AcceptLoopAsync(TcpListener listener, CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var client = await listener.AcceptTcpClientAsync(cancellationToken).ConfigureAwait(false);
                client.NoDelay = true;
                var stream = client.GetStream();
                var read = await NetworkFrameCodec.ReadAsync(stream, cancellationToken).ConfigureAwait(false);
                if (read.IsFailure || read.Value is null)
                {
                    client.Dispose();
                    continue;
                }

                var message = read.Value;
                if (message.Type != NetworkMessageTypes.JoinRequest || message.Protocol != NetworkOptions.ProtocolVersion)
                {
                    await WriteMessageAsync(stream, NetworkMessage.CreateJoinRejected("Несовместимая версия приложения или протокола."), cancellationToken).ConfigureAwait(false);
                    client.Dispose();
                    continue;
                }

                if (!string.Equals(message.RoomCode, _roomCode, StringComparison.Ordinal))
                {
                    await WriteMessageAsync(stream, NetworkMessage.CreateJoinRejected("Неверный код комнаты."), cancellationToken).ConfigureAwait(false);
                    client.Dispose();
                    continue;
                }

                var busy = false;
                lock (_gate)
                {
                    if (_pendingClient is not null || _stream is not null)
                    {
                        busy = true;
                    }
                    else
                    {
                        _pendingClient = client;
                        _pendingStream = stream;
                        _pendingGuestName = string.IsNullOrWhiteSpace(message.GuestName) ? "Соперник" : message.GuestName.Trim();
                    }
                }

                if (busy)
                {
                    await WriteMessageAsync(stream, NetworkMessage.CreateJoinRejected("Комната уже занята."), cancellationToken).ConfigureAwait(false);
                    client.Dispose();
                    continue;
                }

                JoinRequested?.Invoke(PendingGuestName ?? "Соперник");
            }
        }
        catch (OperationCanceledException)
        {
            // Штатная остановка.
        }
        catch (ObjectDisposedException)
        {
            // Слушатель закрыт.
        }
        catch (SocketException ex) when (!cancellationToken.IsCancellationRequested)
        {
            NetworkLog.NetworkFailed(_logger, ex.Message);
        }
    }

    private async Task ReceiveLoopAsync(NetworkStream stream, CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var read = await NetworkFrameCodec.ReadAsync(stream, cancellationToken).ConfigureAwait(false);
                if (read.IsFailure)
                {
                    CloseActive(read.Error);
                    return;
                }

                if (read.Value is null)
                {
                    CloseActive("Соперник покинул партию.");
                    return;
                }

                lock (_gate)
                {
                    _lastSeen = _time.GetUtcNow();
                }

                var message = read.Value;
                switch (message.Type)
                {
                    case NetworkMessageTypes.MoveRequest:
                        if (message.Moves is { Count: > 0 and <= NetworkOptions.MaxMovesPerRequest } moves)
                        {
                            MoveRequested?.Invoke(moves.AsReadOnly());
                        }
                        else
                        {
                            await WriteMessageAsync(stream, NetworkMessage.CreateRequestRejected("Некорректный запрос хода."), cancellationToken).ConfigureAwait(false);
                        }

                        break;
                    case NetworkMessageTypes.EndTurnRequest:
                        EndTurnRequested?.Invoke();
                        break;
                    case NetworkMessageTypes.UndoRequest:
                        UndoRequested?.Invoke();
                        break;
                    case NetworkMessageTypes.Ping:
                        await WriteMessageAsync(stream, NetworkMessage.CreatePong(), cancellationToken).ConfigureAwait(false);
                        break;
                    case NetworkMessageTypes.Pong:
                        break;
                    case NetworkMessageTypes.Bye:
                        CloseActive("Соперник покинул партию.");
                        return;
                    default:
                        await WriteMessageAsync(stream, NetworkMessage.CreateRequestRejected("Неизвестное сетевое сообщение."), cancellationToken).ConfigureAwait(false);
                        break;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Штатная остановка.
        }
        catch (ObjectDisposedException)
        {
            // Соединение закрыто.
        }
        catch (IOException ex) when (!cancellationToken.IsCancellationRequested)
        {
            CloseActive("Соединение потеряно: " + ex.Message);
        }
    }

    private async Task HeartbeatLoopAsync(NetworkStream stream, CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(NetworkOptions.HeartbeatIntervalMs));
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
            {
                var sent = await WriteMessageAsync(stream, NetworkMessage.CreatePing(), cancellationToken).ConfigureAwait(false);
                if (sent.IsFailure)
                {
                    CloseActive("Соединение потеряно.");
                    return;
                }

                DateTimeOffset last;
                lock (_gate)
                {
                    last = _lastSeen;
                }

                if (_time.GetUtcNow() - last > TimeSpan.FromMilliseconds(NetworkOptions.HeartbeatTimeoutMs))
                {
                    CloseActive("Соперник не отвечает.");
                    return;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Штатная остановка.
        }
        catch (ObjectDisposedException)
        {
            // Соединение закрыто.
        }
    }

    private Task<Result> SendToGuestAsync(NetworkMessage message, CancellationToken cancellationToken)
    {
        NetworkStream? stream;
        lock (_gate)
        {
            stream = _stream;
        }

        return stream is null
            ? Task.FromResult(Result.Fail("Гость ещё не подключён."))
            : WriteMessageAsync(stream, message, cancellationToken);
    }

    private async Task<Result> WriteMessageAsync(NetworkStream stream, NetworkMessage message, CancellationToken cancellationToken)
    {
        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await NetworkFrameCodec.WriteAsync(stream, message, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    private void CloseActive(string reason)
    {
        if (Interlocked.Exchange(ref _disconnectRaised, 1) != 0)
        {
            return;
        }

        TcpClient? client;
        lock (_gate)
        {
            client = _client;
            _client = null;
            _stream = null;
        }

        client?.Dispose();
        NetworkLog.ConnectionClosed(_logger, reason);
        Disconnected?.Invoke(reason);
    }
}
