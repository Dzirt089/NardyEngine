using System.Net.Sockets;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Nardy.App.Services.Network;

/// <summary>TCP-клиент локальной партии: подключается к комнате и получает снимки от ведущего.</summary>
public sealed class LanGameClient : IAsyncDisposable
{
    private readonly TimeProvider _time;
    private readonly ILogger<LanGameClient> _logger;
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private TcpClient? _client;
    private NetworkStream? _stream;
    private CancellationTokenSource? _cts;
    private Task? _receiveLoop;
    private Task? _heartbeatLoop;
    private DateTimeOffset _lastSeen;
    private int _disconnectRaised;
    private volatile bool _intentional;

    /// <summary>Создаёт клиент.</summary>
    /// <param name="time">Часы.</param>
    /// <param name="logger">Журнал.</param>
    public LanGameClient(TimeProvider? time = null, ILogger<LanGameClient>? logger = null)
    {
        _time = time ?? TimeProvider.System;
        _logger = logger ?? NullLogger<LanGameClient>.Instance;
    }

    /// <summary>Пришёл новый снимок состояния от ведущего.</summary>
    public event Action<NetworkGameSnapshot>? StateReceived;

    /// <summary>Ведущий отклонил запрос гостя.</summary>
    public event Action<string>? RequestRejected;

    /// <summary>Соединение потеряно или ведущий завершил партию.</summary>
    public event Action<string>? Disconnected;

    /// <summary>Есть активное соединение с комнатой.</summary>
    public bool IsConnected => _stream is not null;

    /// <summary>Подключается к комнате и ждёт подтверждения ведущего.</summary>
    /// <param name="host">IPv4-адрес или имя ведущего.</param>
    /// <param name="port">TCP-порт.</param>
    /// <param name="roomCode">Код комнаты.</param>
    /// <param name="guestName">Имя гостя.</param>
    /// <param name="cancellationToken">Отмена.</param>
    /// <returns>Стартовый снимок или отказ.</returns>
    public async Task<Result<NetworkGameSnapshot>> JoinAsync(
        string host,
        int port,
        string roomCode,
        string guestName,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(host) || port is < 1 or > 65535)
        {
            return Result<NetworkGameSnapshot>.Fail("Некорректный адрес или порт комнаты.");
        }

        if (string.IsNullOrWhiteSpace(roomCode))
        {
            return Result<NetworkGameSnapshot>.Fail("Укажите код комнаты.");
        }

        if (_stream is not null)
        {
            return Result<NetworkGameSnapshot>.Fail("Вы уже подключены к комнате.");
        }

        var client = new TcpClient();
        NetworkStream? stream = null;
        try
        {
            using (var connectCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
            {
                connectCts.CancelAfter(NetworkOptions.ConnectTimeoutMs);
                await client.ConnectAsync(host.Trim(), port, connectCts.Token).ConfigureAwait(false);
            }

            client.NoDelay = true;
            stream = client.GetStream();
            var sent = await NetworkFrameCodec.WriteAsync(
                stream,
                NetworkMessage.CreateJoinRequest(roomCode.Trim(), string.IsNullOrWhiteSpace(guestName) ? "Гость" : guestName.Trim()),
                cancellationToken).ConfigureAwait(false);
            if (sent.IsFailure)
            {
                client.Dispose();
                return Result<NetworkGameSnapshot>.Fail(sent.Error);
            }

            Result<NetworkMessage?> response;
            using (var acceptCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
            {
                acceptCts.CancelAfter(NetworkOptions.JoinAcceptTimeoutMs);
                response = await NetworkFrameCodec.ReadAsync(stream, acceptCts.Token).ConfigureAwait(false);
            }

            if (response.IsFailure)
            {
                client.Dispose();
                return Result<NetworkGameSnapshot>.Fail(response.Error);
            }

            var message = response.Value;
            if (message is null)
            {
                client.Dispose();
                return Result<NetworkGameSnapshot>.Fail("Ведущий закрыл соединение до подтверждения.");
            }

            if (message.Type == NetworkMessageTypes.JoinRejected)
            {
                client.Dispose();
                return Result<NetworkGameSnapshot>.Fail(string.IsNullOrWhiteSpace(message.Error) ? "Ведущий отклонил подключение." : message.Error);
            }

            if (message.Type != NetworkMessageTypes.JoinAccepted || message.State is null)
            {
                client.Dispose();
                return Result<NetworkGameSnapshot>.Fail("Ведущий прислал неожиданный ответ.");
            }

            _client = client;
            _stream = stream;
            _lastSeen = _time.GetUtcNow();
            _disconnectRaised = 0;
            _intentional = false;
            _cts = new CancellationTokenSource();
            _receiveLoop = Task.Run(() => ReceiveLoopAsync(stream, _cts.Token));
            _heartbeatLoop = Task.Run(() => HeartbeatLoopAsync(stream, _cts.Token));
            return Result<NetworkGameSnapshot>.Ok(message.State);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            client.Dispose();
            return Result<NetworkGameSnapshot>.Fail("Подключение отменено.");
        }
        catch (OperationCanceledException)
        {
            client.Dispose();
            return Result<NetworkGameSnapshot>.Fail("Не удалось подключиться: превышено время ожидания.");
        }
        catch (SocketException ex)
        {
            client.Dispose();
            NetworkLog.NetworkFailed(_logger, ex.Message);
            return Result<NetworkGameSnapshot>.Fail("Не удалось подключиться к комнате: " + ex.Message);
        }
        catch (IOException ex)
        {
            client.Dispose();
            NetworkLog.NetworkFailed(_logger, ex.Message);
            return Result<NetworkGameSnapshot>.Fail("Соединение с комнатой потеряно: " + ex.Message);
        }
    }

    /// <summary>Отправляет ведущему запрос хода.</summary>
    /// <param name="moves">Шаги хода.</param>
    /// <param name="cancellationToken">Отмена.</param>
    /// <returns>Успех или отказ.</returns>
    public Task<Result> SendMoveRequestAsync(IReadOnlyList<NetworkMove> moves, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(moves);
        if (moves.Count is 0 or > NetworkOptions.MaxMovesPerRequest)
        {
            return Task.FromResult(Result.Fail("Некорректное число шагов в запросе хода."));
        }

        return SendAsync(NetworkMessage.CreateMoveRequest(moves), cancellationToken);
    }

    /// <summary>Отправляет ведущему запрос завершения хода.</summary>
    /// <param name="cancellationToken">Отмена.</param>
    /// <returns>Успех или отказ.</returns>
    public Task<Result> SendEndTurnRequestAsync(CancellationToken cancellationToken = default) =>
        SendAsync(NetworkMessage.CreateEndTurnRequest(), cancellationToken);

    /// <summary>Отправляет ведущему запрос отмены последнего шага хода.</summary>
    /// <param name="cancellationToken">Отмена.</param>
    /// <returns>Успех или отказ.</returns>
    public Task<Result> SendUndoRequestAsync(CancellationToken cancellationToken = default) =>
        SendAsync(NetworkMessage.CreateUndoRequest(), cancellationToken);

    /// <summary>Корректно покидает комнату.</summary>
    /// <returns>Задача завершения.</returns>
    public async Task LeaveAsync()
    {
        _intentional = true;
        var stream = _stream;
        if (stream is not null)
        {
            try
            {
                await WriteAsync(stream, NetworkMessage.CreateBye(), CancellationToken.None).ConfigureAwait(false);
            }
            catch (ObjectDisposedException)
            {
                // Соединение уже закрыто.
            }
        }

        CloseTransport();
        _cts?.Cancel();
        foreach (var task in new[] { _receiveLoop, _heartbeatLoop })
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

        _receiveLoop = null;
        _heartbeatLoop = null;
        _cts?.Dispose();
        _cts = null;
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await LeaveAsync().ConfigureAwait(false);
        _writeLock.Dispose();
    }

    private async Task<Result> SendAsync(NetworkMessage message, CancellationToken cancellationToken)
    {
        var stream = _stream;
        if (stream is null)
        {
            return Result.Fail("Нет соединения с комнатой.");
        }

        var result = await WriteAsync(stream, message, cancellationToken).ConfigureAwait(false);
        if (result.IsFailure)
        {
            CloseActive(result.Error);
        }

        return result;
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
                    CloseActive("Ведущий закрыл соединение.");
                    return;
                }

                _lastSeen = _time.GetUtcNow();
                var message = read.Value;
                switch (message.Type)
                {
                    case NetworkMessageTypes.StateUpdate:
                        if (message.State is not null)
                        {
                            StateReceived?.Invoke(message.State);
                        }

                        break;
                    case NetworkMessageTypes.RequestRejected:
                        RequestRejected?.Invoke(string.IsNullOrWhiteSpace(message.Error) ? "Ход отклонён." : message.Error);
                        break;
                    case NetworkMessageTypes.Ping:
                        await WriteAsync(stream, NetworkMessage.CreatePong(), cancellationToken).ConfigureAwait(false);
                        break;
                    case NetworkMessageTypes.Pong:
                        break;
                    case NetworkMessageTypes.Bye:
                        CloseActive("Ведущий завершил партию.");
                        return;
                    default:
                        CloseActive("Ведущий прислал неизвестное сообщение.");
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
                var sent = await WriteAsync(stream, NetworkMessage.CreatePing(), cancellationToken).ConfigureAwait(false);
                if (sent.IsFailure)
                {
                    CloseActive("Соединение потеряно.");
                    return;
                }

                if (_time.GetUtcNow() - _lastSeen > TimeSpan.FromMilliseconds(NetworkOptions.HeartbeatTimeoutMs))
                {
                    CloseActive("Ведущий не отвечает.");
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

    private async Task<Result> WriteAsync(NetworkStream stream, NetworkMessage message, CancellationToken cancellationToken)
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
        if (_intentional || Interlocked.Exchange(ref _disconnectRaised, 1) != 0)
        {
            return;
        }

        CloseTransport();
        _cts?.Cancel();
        NetworkLog.ConnectionClosed(_logger, reason);
        Disconnected?.Invoke(reason);
    }

    private void CloseTransport()
    {
        var client = _client;
        _client = null;
        _stream = null;
        client?.Dispose();
    }
}
