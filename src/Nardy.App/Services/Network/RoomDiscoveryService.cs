using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Nardy.App.Services.Network;

/// <summary>Периодически рассылает UDP-объявление комнаты в локальную сеть.</summary>
public sealed class RoomAnnouncer : IAsyncDisposable
{
    private readonly RoomAnnouncement _announcement;
    private readonly IReadOnlyList<IPAddress> _addresses;
    private readonly int _port;
    private readonly TimeSpan _interval;
    private readonly ILogger<RoomAnnouncer> _logger;
    private CancellationTokenSource? _cts;
    private UdpClient? _udp;
    private Task? _loop;

    /// <summary>Создаёт рассыльщик.</summary>
    /// <param name="announcement">Объявление.</param>
    /// <param name="addresses">Адреса рассылки; по умолчанию определяются по интерфейсам.</param>
    /// <param name="port">Порт обнаружения.</param>
    /// <param name="interval">Интервал рассылки; по умолчанию из <see cref="NetworkOptions"/>.</param>
    /// <param name="logger">Журнал.</param>
    public RoomAnnouncer(
        RoomAnnouncement announcement,
        IReadOnlyList<IPAddress>? addresses = null,
        int port = NetworkOptions.DiscoveryPort,
        TimeSpan? interval = null,
        ILogger<RoomAnnouncer>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(announcement);
        _announcement = announcement;
        _addresses = addresses ?? LanNetwork.GetBroadcastAddresses(logger);
        _port = port;
        _interval = interval ?? TimeSpan.FromMilliseconds(NetworkOptions.AnnouncementIntervalMs);
        _logger = logger ?? NullLogger<RoomAnnouncer>.Instance;
    }

    /// <summary>Запускает фоновую рассылку.</summary>
    public void Start()
    {
        if (_loop is not null)
        {
            return;
        }

        _udp = new UdpClient(AddressFamily.InterNetwork) { EnableBroadcast = true };
        _cts = new CancellationTokenSource();
        _loop = LoopAsync(_cts.Token);
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        _cts?.Cancel();
        if (_loop is not null)
        {
            try
            {
                await _loop.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // Остановка рассылки — штатное завершение.
            }
        }

        _udp?.Dispose();
        _udp = null;
        _cts?.Dispose();
        _cts = null;
        _loop = null;
    }

    private async Task LoopAsync(CancellationToken cancellationToken)
    {
        var payload = RoomDiscoveryProtocol.Encode(_announcement);
        var endpoints = _addresses.Select(address => new IPEndPoint(address, _port)).ToArray();
        using var timer = new PeriodicTimer(_interval);
        try
        {
            do
            {
                foreach (var endpoint in endpoints)
                {
                    try
                    {
                        await _udp!.SendAsync(payload, endpoint, cancellationToken).ConfigureAwait(false);
                    }
                    catch (SocketException ex)
                    {
                        NetworkLog.NetworkFailed(_logger, ex.Message);
                    }
                }
            }
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false));
        }
        catch (OperationCanceledException)
        {
            // Остановка рассылки.
        }
        catch (ObjectDisposedException)
        {
            // Сокет закрыт при остановке.
        }
    }
}

/// <summary>Слушает UDP-объявления комнат и хранит живые комнаты.</summary>
public sealed class RoomWatcher : IAsyncDisposable
{
    private readonly int _port;
    private readonly TimeProvider _time;
    private readonly ILogger<RoomWatcher> _logger;
    private readonly Dictionary<string, RoomInfo> _rooms = new(StringComparer.Ordinal);
    private readonly object _gate = new();
    private UdpClient? _udp;
    private CancellationTokenSource? _cts;
    private Task? _receiveLoop;
    private Task? _pruneLoop;

    /// <summary>Создаёт наблюдатель.</summary>
    /// <param name="port">Порт обнаружения; 0 — свободный порт.</param>
    /// <param name="time">Часы.</param>
    /// <param name="logger">Журнал.</param>
    public RoomWatcher(int port = NetworkOptions.DiscoveryPort, TimeProvider? time = null, ILogger<RoomWatcher>? logger = null)
    {
        _port = port;
        _time = time ?? TimeProvider.System;
        _logger = logger ?? NullLogger<RoomWatcher>.Instance;
    }

    /// <summary>Комнаты обновились или истекли.</summary>
    public event Action? RoomsChanged;

    /// <summary>Фактический порт прослушивания (полезен при port=0).</summary>
    public int LocalPort => ((IPEndPoint?)_udp?.Client.LocalEndPoint)?.Port ?? _port;

    /// <summary>Текущий список живых комнат.</summary>
    public IReadOnlyList<RoomInfo> Rooms
    {
        get
        {
            lock (_gate)
            {
                return _rooms.Values.OrderBy(room => room.HostName, StringComparer.Ordinal).ToList().AsReadOnly();
            }
        }
    }

    /// <summary>Запускает приём объявлений.</summary>
    public void Start()
    {
        if (_udp is not null)
        {
            return;
        }

        var udp = new UdpClient(AddressFamily.InterNetwork);
        udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
        udp.Client.Bind(new IPEndPoint(IPAddress.Any, _port));
        _udp = udp;
        _cts = new CancellationTokenSource();
        _receiveLoop = ReceiveLoopAsync(udp, _cts.Token);
        _pruneLoop = PruneLoopAsync(_cts.Token);
    }

    /// <summary>Удаляет устаревшие комнаты по текущему времени; возвращает число изменений.</summary>
    /// <returns>Сколько комнат удалено.</returns>
    public int PruneExpired()
    {
        var now = _time.GetUtcNow();
        var changed = false;
        lock (_gate)
        {
            foreach (var room in _rooms.Values.Where(room => now - room.LastSeen > TimeSpan.FromMilliseconds(NetworkOptions.RoomLifetimeMs)).ToList())
            {
                changed |= _rooms.Remove(room.RoomCode);
            }
        }

        if (changed)
        {
            RoomsChanged?.Invoke();
        }

        return changed ? 1 : 0;
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        _cts?.Cancel();
        _udp?.Dispose();
        _udp = null;
        foreach (var task in new[] { _receiveLoop, _pruneLoop })
        {
            if (task is not null)
            {
                try
                {
                    await task.ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    // Штатная остановка наблюдателя.
                }
            }
        }

        _receiveLoop = null;
        _pruneLoop = null;
        _cts?.Dispose();
        _cts = null;
    }

    private async Task ReceiveLoopAsync(UdpClient udp, CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var result = await udp.ReceiveAsync(cancellationToken).ConfigureAwait(false);
                var decoded = RoomDiscoveryProtocol.Decode(result.Buffer);
                if (decoded.IsFailure)
                {
                    continue;
                }

                var announcement = decoded.Value;
                var address = result.RemoteEndPoint.Address;
                if (!string.IsNullOrWhiteSpace(announcement.HostAddress)
                    && IPAddress.TryParse(announcement.HostAddress, out var advertised)
                    && !IPAddress.IsLoopback(advertised)
                    && !advertised.Equals(IPAddress.Any))
                {
                    address = advertised;
                }

                var room = new RoomInfo(
                    announcement.RoomCode,
                    announcement.Variant,
                    announcement.HostName,
                    address.ToString(),
                    announcement.TcpPort,
                    _time.GetUtcNow());
                var changed = false;
                lock (_gate)
                {
                    if (!_rooms.TryGetValue(room.RoomCode, out var existing) || existing != room)
                    {
                        _rooms[room.RoomCode] = room;
                        changed = true;
                    }
                }

                if (changed)
                {
                    RoomsChanged?.Invoke();
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Штатная остановка.
        }
        catch (SocketException ex) when (!cancellationToken.IsCancellationRequested)
        {
            NetworkLog.NetworkFailed(_logger, ex.Message);
        }
        catch (ObjectDisposedException)
        {
            // Сокет закрыт при остановке.
        }
    }

    private async Task PruneLoopAsync(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
            {
                PruneExpired();
            }
        }
        catch (OperationCanceledException)
        {
            // Штатная остановка.
        }
    }
}
