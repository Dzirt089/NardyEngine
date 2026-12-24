using System.Text;
using Nardy.App.Services.Network;

namespace Nardy.App.Tests;

public sealed class NetworkLayerTests
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);

    private static NetworkGameSnapshot StartSnapshot()
    {
        var board = new ShortRules().CreateInitialBoard();
        return new NetworkGameSnapshot
        {
            Variant = NardyVariant.Short.Name,
            CurrentPlayer = PlayerColor.White.Name,
            TurnActor = PlayerColor.White.Name,
            Board = NetworkBoardCodec.Encode(board),
            TurnStartBoard = NetworkBoardCodec.Encode(board),
            TurnStartDice = new[] { 3, 1 },
        };
    }

    [Fact]
    public async Task Кадр_сообщения_читается_обратно()
    {
        using var stream = new MemoryStream();
        var message = NetworkMessage.CreateMoveRequest(new[] { new NetworkMove { From = 13, To = 10, Die = 3 } });

        var written = await NetworkFrameCodec.WriteAsync(stream, message);
        stream.Position = 0;
        var read = await NetworkFrameCodec.ReadAsync(stream);

        Assert.True(written.IsSuccess);
        Assert.True(read.Value is not null);
        Assert.Equal(NetworkMessageTypes.MoveRequest, read.Value!.Type);
        Assert.Equal(13, read.Value.Moves![0].From);
    }

    [Fact]
    public async Task Пустой_поток_даёт_чистое_завершение()
    {
        using var stream = new MemoryStream();

        var read = await NetworkFrameCodec.ReadAsync(stream);

        Assert.True(read.IsSuccess);
        Assert.Null(read.Value);
    }

    [Fact]
    public async Task Некорректная_длина_кадра_отклоняется()
    {
        using var stream = new MemoryStream(new byte[] { 0, 0, 0, 0 });

        var read = await NetworkFrameCodec.ReadAsync(stream);

        Assert.True(read.IsFailure);
        Assert.Contains("длина", read.Error);
    }

    [Fact]
    public async Task Обрезанное_сообщение_отклоняется()
    {
        using var stream = new MemoryStream(new byte[] { 0, 0, 0, 10, 123 });

        var read = await NetworkFrameCodec.ReadAsync(stream);

        Assert.True(read.IsFailure);
        Assert.Contains("закрыто", read.Error);
    }

    [Fact]
    public void Доска_кодируется_и_декодируется_без_потерь()
    {
        var board = new LongRules().CreateInitialBoard();

        var decoded = NetworkBoardCodec.Decode(NetworkBoardCodec.Encode(board));

        Assert.True(decoded.IsSuccess);
        Assert.Equal(board, decoded.Value);
    }

    [Fact]
    public void Снимок_восстанавливает_позицию_после_шага_и_передаёт_очередь()
    {
        var rules = new ShortRules();
        var snapshot = StartSnapshot();
        var state = snapshot.Restore(rules).Value;
        var move = state.GetLegalMoves()[0];
        var result = state.ApplyMove(move);
        snapshot.Board = NetworkBoardCodec.Encode(state.Board);
        snapshot.CurrentPlayer = state.CurrentPlayer.Name;
        snapshot.TurnActor = PlayerColor.White.Name;
        snapshot.TurnMoves = new List<NetworkMove> { NetworkMove.FromMove(result.Move) };
        snapshot.AwaitingEndTurn = result.TurnCompleted;
        snapshot.TurnStartDice = state.Dice is null ? snapshot.TurnStartDice : new[] { state.Dice.Value.First, state.Dice.Value.Second };

        var restored = snapshot.Restore(rules);

        Assert.True(restored.IsSuccess, restored.Error);
        Assert.Equal(state.Board, restored.Value.Board);
        Assert.Equal(state.CurrentPlayer, restored.Value.CurrentPlayer);
        Assert.Equal(state.RemainingDice, restored.Value.RemainingDice);
    }

    [Fact]
    public void Снимок_длинных_нард_сохраняет_шаг_с_головы()
    {
        var rules = new LongRules();
        var initial = rules.CreateInitialBoard();
        var state = new GameState(rules, initial, PlayerColor.White);
        var dice = Dice.TryCreate(2, 1).Value;
        Assert.True(state.Roll(dice).IsSuccess);
        var result = state.ApplyMove(state.GetLegalMoves()[0]);
        Assert.True(result.IsSuccess, result.Error);
        var snapshot = new NetworkGameSnapshot
        {
            Variant = NardyVariant.Long.Name,
            CurrentPlayer = state.CurrentPlayer.Name,
            TurnActor = PlayerColor.White.Name,
            Board = NetworkBoardCodec.Encode(state.Board),
            TurnStartBoard = NetworkBoardCodec.Encode(initial),
            TurnStartDice = new[] { dice.First, dice.Second },
            TurnMoves = new List<NetworkMove> { NetworkMove.FromMove(result.Move) },
        };

        var restored = snapshot.Restore(rules);

        Assert.True(restored.IsSuccess, restored.Error);
        Assert.Equal(state.Board, restored.Value.Board);
        Assert.Equal(state.RemainingDice, restored.Value.RemainingDice);
    }

    [Fact]
    public void Сетевой_ход_выброса_чёрной_шашки_восстанавливается_в_ход_ядра()
    {
        var move = Move.BearOff(Point.FromNumber(19), 6);

        var restored = NetworkMove.FromMove(move).ToMove();

        Assert.Equal(move, restored);
    }

    [Fact]
    public void Снимок_с_выбросом_шашки_восстанавливается()
    {
        var rules = new ShortRules();
        var initial = Board.CreateEmpty()
            .WithPoint(Point.FromNumber(19), PlayerColor.Black, 1)
            .WithPoint(Point.FromNumber(22), PlayerColor.Black, 1)
            .WithHome(PlayerColor.Black, 13);
        var state = new GameState(rules, initial, PlayerColor.Black);
        var dice = Dice.TryCreate(6, 5).Value;
        Assert.True(state.Roll(dice).IsSuccess);
        var applied = state.ApplyMove(Move.BearOff(Point.FromNumber(19), 6));
        Assert.True(applied.IsSuccess, applied.Error);
        var snapshot = new NetworkGameSnapshot
        {
            Variant = NardyVariant.Short.Name,
            CurrentPlayer = state.CurrentPlayer.Name,
            TurnActor = PlayerColor.Black.Name,
            Board = NetworkBoardCodec.Encode(state.Board),
            TurnStartBoard = NetworkBoardCodec.Encode(initial),
            TurnStartDice = new[] { dice.First, dice.Second },
            TurnMoves = new List<NetworkMove> { NetworkMove.FromMove(applied.Move) },
        };

        var restored = snapshot.Restore(rules);

        Assert.True(restored.IsSuccess, restored.Error);
        Assert.Equal(state.Board, restored.Value.Board);
    }

    [Fact]
    public void Снимок_с_расхождением_доски_отклоняется()
    {
        var snapshot = StartSnapshot();
        snapshot.Board = NetworkBoardCodec.Encode(new LongRules().CreateInitialBoard());

        Assert.True(snapshot.Restore(new ShortRules()).IsFailure);
    }

    [Fact]
    public void Объявление_комнаты_проверяет_магию_и_версию()
    {
        var bytes = RoomDiscoveryProtocol.Encode(new RoomAnnouncement { RoomCode = "1234", TcpPort = 47820, HostName = "Хост", HostAddress = "192.168.3.77" });
        var decoded = RoomDiscoveryProtocol.Decode(bytes);
        var invalid = RoomDiscoveryProtocol.Decode(Encoding.UTF8.GetBytes("{\"magic\":\"other\"}"));

        Assert.True(decoded.IsSuccess);
        Assert.Equal("1234", decoded.Value.RoomCode);
        Assert.Equal("192.168.3.77", decoded.Value.HostAddress);
        Assert.True(invalid.IsFailure);
    }

    [Fact]
    public async Task Наблюдатель_берёт_адрес_ведущего_из_объявления()
    {
        await using var watcher = new RoomWatcher(0, TimeProvider.System);
        var found = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        watcher.RoomsChanged += () =>
        {
            if (watcher.Rooms.Count > 0)
            {
                found.TrySetResult(true);
            }
        };
        watcher.Start();
        await using var announcer = new RoomAnnouncer(
            new RoomAnnouncement { RoomCode = "4322", TcpPort = 47820, HostName = "Хост", HostAddress = "192.168.3.77", Variant = NardyVariant.Short.Name },
            new[] { System.Net.IPAddress.Loopback },
            watcher.LocalPort,
            TimeSpan.FromMilliseconds(50));
        announcer.Start();

        await found.Task.WaitAsync(Wait);

        Assert.Contains(watcher.Rooms, room => room.RoomCode == "4322" && room.Address == "192.168.3.77");
    }

    [Fact]
    public async Task Наблюдатель_находит_комнату_по_loopback_и_удаляет_устаревшую()
    {
        var clock = new MutableTimeProvider(new DateTimeOffset(2026, 12, 19, 12, 0, 0, TimeSpan.Zero));
        await using var watcher = new RoomWatcher(0, clock);
        var found = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        watcher.RoomsChanged += () =>
        {
            if (watcher.Rooms.Count > 0)
            {
                found.TrySetResult(true);
            }
        };
        watcher.Start();
        await using var announcer = new RoomAnnouncer(
            new RoomAnnouncement { RoomCode = "4321", TcpPort = 47820, HostName = "Хост", Variant = NardyVariant.Short.Name },
            new[] { System.Net.IPAddress.Loopback },
            watcher.LocalPort,
            // Одно объявление: часы подменяются, и повторная рассылка после сдвига делала бы комнату свежей (гонка на CI).
            TimeSpan.FromHours(1));
        announcer.Start();

        await found.Task.WaitAsync(Wait);

        Assert.Contains(watcher.Rooms, room => room.RoomCode == "4321" && room.TcpPort == 47820);

        clock.Advance(TimeSpan.FromSeconds(7));
        watcher.PruneExpired();

        Assert.Empty(watcher.Rooms);
    }

    [Fact]
    public async Task Хост_и_клиент_проходят_рукопожатие_и_обмен_снимками()
    {
        await using var host = new LanGameHost(NardyVariant.Short.Name, "Ведущий", "1234");
        await host.StartAsync(0);
        var joinRequested = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        host.JoinRequested += name => joinRequested.TrySetResult(name);
        var snapshot = StartSnapshot();
        await using var client = new LanGameClient();
        var joinTask = client.JoinAsync("127.0.0.1", host.TcpPort, "1234", "Гость");
        var guestName = await joinRequested.Task.WaitAsync(Wait);
        Assert.Equal("Гость", guestName);

        var accepted = await host.AcceptGuestAsync(snapshot);
        var joined = await joinTask.WaitAsync(Wait);

        Assert.True(accepted.IsSuccess, accepted.Error);
        Assert.True(joined.IsSuccess, joined.Error);
        Assert.Equal("1234", host.RoomCode);

        var moveRequested = new TaskCompletionSource<IReadOnlyList<NetworkMove>>(TaskCreationOptions.RunContinuationsAsynchronously);
        host.MoveRequested += moves => moveRequested.TrySetResult(moves);
        var sent = await client.SendMoveRequestAsync(new[] { new NetworkMove { From = 13, To = 10, Die = 3 } });
        var moves = await moveRequested.Task.WaitAsync(Wait);

        Assert.True(sent.IsSuccess, sent.Error);
        Assert.Equal(13, moves[0].From);

        var stateReceived = new TaskCompletionSource<NetworkGameSnapshot>(TaskCreationOptions.RunContinuationsAsynchronously);
        client.StateReceived += state => stateReceived.TrySetResult(state);
        snapshot.MovesPlayed = 1;
        await host.SendStateAsync(snapshot);
        var updated = await stateReceived.Task.WaitAsync(Wait);

        Assert.Equal(1, updated.MovesPlayed);
    }

    [Fact]
    public async Task Хост_отклоняет_неверный_код_комнаты()
    {
        await using var host = new LanGameHost(NardyVariant.Short.Name, "Ведущий", "1234");
        await host.StartAsync(0);
        await using var client = new LanGameClient();

        var joined = await client.JoinAsync("127.0.0.1", host.TcpPort, "9999", "Гость");

        Assert.True(joined.IsFailure);
        Assert.Contains("Неверный код", joined.Error);
    }
}

internal sealed class MutableTimeProvider : TimeProvider
{
    private DateTimeOffset _now;

    public MutableTimeProvider(DateTimeOffset now) => _now = now;

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan delta) => _now += delta;
}
