using Nardy.App.Services.Network;

namespace Nardy.App.Tests.Support;

/// <summary>Управляемая заглушка локального сетевого сервиса для тестов модели представления.</summary>
internal sealed class FakeLanGameService : ILanGameService
{
    private readonly List<RoomInfo> _rooms = new();

    public event Action<string>? JoinRequested;

    public event Action<IReadOnlyList<NetworkMove>>? MoveRequested;

    public event Action? EndTurnRequested;

    public event Action? UndoRequested;

    public event Action<NetworkGameSnapshot>? StateReceived;

    public event Action<string>? RequestRejected;

    public event Action<string>? Disconnected;

    public event Action? RoomsChanged;

    public IReadOnlyList<RoomInfo> Rooms => _rooms.AsReadOnly();

    public bool IsHosting { get; private set; }

    public NetworkHostInfo? HostInfo { get; private set; }

    public string? PendingGuestName { get; set; }

    public bool IsGuestConnected { get; set; }

    public bool Watching { get; private set; }

    public int LeaveCalls { get; private set; }

    public Func<string, string, Task<Result>>? OnStartHosting { get; set; }

    public Func<NetworkGameSnapshot, Task<Result>>? OnAcceptGuest { get; set; }

    public Func<string, int, string, string, Task<Result<NetworkGameSnapshot>>>? OnJoin { get; set; }

    public List<NetworkMove> LastMoveRequest { get; } = new();

    public int EndTurnRequests { get; private set; }

    public int UndoRequests { get; private set; }

    public Func<NetworkGameSnapshot, Task<Result>>? OnSendState { get; set; }

    public Func<Task<Result>>? OnSendEndTurn { get; set; }

    public Func<Task<Result>>? OnSendUndo { get; set; }

    public Func<IReadOnlyList<NetworkMove>, Task<Result>>? OnSendMoveRequest { get; set; }

    public Func<string, Task<Result>>? OnSendRejected { get; set; }

    public NetworkGameSnapshot? LastStateSent { get; private set; }

    public List<string> Rejections { get; } = new();

    public void StartWatching() => Watching = true;

    public void StopWatching() => Watching = false;

    public async Task<Result> StartHostingAsync(string variant, string hostName, CancellationToken cancellationToken = default)
    {
        var result = OnStartHosting is null
            ? Result.Ok()
            : await OnStartHosting(variant, hostName).ConfigureAwait(false);
        if (result.IsSuccess)
        {
            IsHosting = true;
            HostInfo = new NetworkHostInfo("1234", "192.168.1.10", 47820, variant);
        }

        return result;
    }

    public async Task<Result> AcceptGuestAsync(NetworkGameSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        var result = OnAcceptGuest is null ? Result.Ok() : await OnAcceptGuest(snapshot).ConfigureAwait(false);
        if (result.IsSuccess)
        {
            IsGuestConnected = true;
            PendingGuestName = null;
        }

        return result;
    }

    public Task<Result> RejectGuestAsync(string error, CancellationToken cancellationToken = default)
    {
        PendingGuestName = null;
        return Task.FromResult(Result.Ok());
    }

    public Task<Result<NetworkGameSnapshot>> JoinAsync(string address, int port, string roomCode, string guestName, CancellationToken cancellationToken = default) =>
        OnJoin is null
            ? Task.FromResult(Result<NetworkGameSnapshot>.Fail("Нет комнаты."))
            : OnJoin(address, port, roomCode, guestName);

    public Task<Result> SendStateAsync(NetworkGameSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        LastStateSent = snapshot;
        return OnSendState is null ? Task.FromResult(Result.Ok()) : OnSendState(snapshot);
    }

    public Task<Result> SendRequestRejectedAsync(string error, CancellationToken cancellationToken = default)
    {
        Rejections.Add(error);
        return OnSendRejected is null ? Task.FromResult(Result.Ok()) : OnSendRejected(error);
    }

    public Task<Result> SendMoveRequestAsync(IReadOnlyList<NetworkMove> moves, CancellationToken cancellationToken = default)
    {
        LastMoveRequest.Clear();
        LastMoveRequest.AddRange(moves);
        return OnSendMoveRequest is null ? Task.FromResult(Result.Ok()) : OnSendMoveRequest(moves);
    }

    public async Task<Result> SendEndTurnRequestAsync(CancellationToken cancellationToken = default)
    {
        EndTurnRequests++;
        return OnSendEndTurn is null ? Result.Ok() : await OnSendEndTurn().ConfigureAwait(false);
    }

    public async Task<Result> SendUndoRequestAsync(CancellationToken cancellationToken = default)
    {
        UndoRequests++;
        return OnSendUndo is null ? Result.Ok() : await OnSendUndo().ConfigureAwait(false);
    }

    public Task LeaveAsync()
    {
        LeaveCalls++;
        IsHosting = false;
        HostInfo = null;
        IsGuestConnected = false;
        PendingGuestName = null;
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    public void AddRoom(RoomInfo room)
    {
        _rooms.Clear();
        _rooms.Add(room);
        RoomsChanged?.Invoke();
    }

    public void ClearRooms()
    {
        _rooms.Clear();
        RoomsChanged?.Invoke();
    }

    public void RaiseJoinRequested(string name)
    {
        PendingGuestName = name;
        JoinRequested?.Invoke(name);
    }

    public void RaiseMoveRequested(IReadOnlyList<NetworkMove> moves) => MoveRequested?.Invoke(moves);

    public void RaiseEndTurnRequested() => EndTurnRequested?.Invoke();

    public void RaiseUndoRequested() => UndoRequested?.Invoke();

    public void RaiseStateReceived(NetworkGameSnapshot state) => StateReceived?.Invoke(state);

    public void RaiseRequestRejected(string error) => RequestRejected?.Invoke(error);

    public void RaiseDisconnected(string reason) => Disconnected?.Invoke(reason);
}
