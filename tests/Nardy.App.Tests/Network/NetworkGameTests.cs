using Nardy.App.Services.Network;
using Nardy.App.Tests.Support;
using Nardy.App.ViewModels;

namespace Nardy.App.Tests;

public sealed class NetworkGameTests
{
    private sealed class Pair
    {
        public required ViewModelFixture Host { get; init; }

        public required ViewModelFixture Guest { get; init; }

        public required FakeLanGameService HostService { get; init; }

        public required FakeLanGameService GuestService { get; init; }

        public required NetworkGameSnapshot Start { get; set; }
    }

    private static async Task<Pair> SetupAsync(NardyVariant? variant = null)
    {
        var hostService = new FakeLanGameService();
        var guestService = new FakeLanGameService();
        NetworkGameSnapshot? start = null;
        hostService.OnAcceptGuest = snapshot =>
        {
            start = snapshot;
            return Task.FromResult(Result.Ok());
        };
        hostService.OnSendState = snapshot =>
        {
            guestService.RaiseStateReceived(snapshot);
            return Task.FromResult(Result.Ok());
        };
        hostService.OnSendRejected = error =>
        {
            guestService.RaiseRequestRejected(error);
            return Task.FromResult(Result.Ok());
        };
        guestService.OnJoin = (_, _, _, _) => Task.FromResult(Result<NetworkGameSnapshot>.Ok(start!));
        guestService.OnSendMoveRequest = moves =>
        {
            hostService.RaiseMoveRequested(moves);
            return Task.FromResult(Result.Ok());
        };
        guestService.OnSendEndTurn = () =>
        {
            hostService.RaiseEndTurnRequested();
            return Task.FromResult(Result.Ok());
        };
        guestService.OnSendUndo = () =>
        {
            hostService.RaiseUndoRequested();
            return Task.FromResult(Result.Ok());
        };

        var host = new ViewModelFixture(1, networkService: hostService);
        var guest = new ViewModelFixture(1, networkService: guestService);
        if (variant is not null)
        {
            host.ViewModel.SelectedVariant = host.ViewModel.Variants.First(option => option.Variant == variant);
        }

        host.ViewModel.OpenFriendGameCommand.Execute(null);
        host.ViewModel.OpenNetworkLobbyCommand.Execute(null);
        await NetworkLobbyTests.Invoke(host, host.ViewModel.CreateRoomCommand);
        hostService.RaiseJoinRequested("Гость");
        host.Dispatcher.RunAll();
        await NetworkLobbyTests.Invoke(host, host.ViewModel.AcceptGuestCommand);
        guest.ViewModel.OpenFriendGameCommand.Execute(null);
        guest.ViewModel.OpenNetworkLobbyCommand.Execute(null);
        guest.ViewModel.ManualAddress = "192.168.1.10";
        guest.ViewModel.ManualPortText = "47820";
        guest.ViewModel.ManualRoomCode = "1234";
        await NetworkLobbyTests.Invoke(guest, guest.ViewModel.JoinManualCommand);
        var pair = new Pair { Host = host, Guest = guest, HostService = hostService, GuestService = guestService, Start = start! };
        return pair;
    }

    private static async Task Pump(params ViewModelFixture[] fixtures)
    {
        for (var i = 0; i < 5; i++)
        {
            foreach (var fixture in fixtures)
            {
                fixture.Dispatcher.RunAll();
            }

            await Task.Delay(5);
        }

        foreach (var fixture in fixtures)
        {
            fixture.Dispatcher.RunAll();
        }
    }

    [Fact]
    public async Task Ведущий_играет_белыми_первым_а_гость_ждёт()
    {
        var pair = await SetupAsync();

        Assert.True(pair.Host.ViewModel.IsNetworkHost);
        Assert.Equal(PlayerColor.White, pair.Host.ViewModel.HumanPlayer);
        Assert.True(pair.Host.ViewModel.IsHumanTurnActive);
        Assert.True(pair.Guest.ViewModel.IsNetworkGuest);
        Assert.Equal(PlayerColor.Black, pair.Guest.ViewModel.HumanPlayer);
        Assert.False(pair.Guest.ViewModel.IsHumanTurnActive);
        Assert.Equal(PlayerColor.White, pair.Guest.ViewModel.Game.CurrentPlayer);
        Assert.Equal("Ход соперника.", pair.Guest.ViewModel.TurnHintText);
    }

    private static async Task PlayHostTurnUntilAwaitingAsync(Pair pair)
    {
        var guard = 0;
        while (!pair.Host.ViewModel.CanEndTurn && guard++ < 20)
        {
            var legal = pair.Host.ViewModel.Game.GetLegalMoves();
            Assert.NotEmpty(legal);
            var result = pair.Host.ViewModel.PlayMove(legal[0]);
            Assert.True(result.IsSuccess, result.Error);
            await Pump(pair.Host, pair.Guest);
        }

        Assert.True(pair.Host.ViewModel.CanEndTurn);
    }

    [Fact]
    public async Task Ведущий_и_гость_получают_одно_стартовое_состояние()
    {
        var pair = await SetupAsync();

        Assert.True(pair.Host.ViewModel.IsArenaOpen && pair.Host.ViewModel.IsNetworkHost);
        Assert.True(pair.Guest.ViewModel.IsArenaOpen && pair.Guest.ViewModel.IsNetworkGuest);
        Assert.Equal(pair.Host.ViewModel.OpeningDice, pair.Guest.ViewModel.Game.Dice);
        Assert.Equal(PlayerColor.White, pair.Host.ViewModel.HumanPlayer);
        Assert.Equal(PlayerColor.Black, pair.Guest.ViewModel.HumanPlayer);
        Assert.False(pair.Host.ViewModel.CanRoll);
        Assert.False(pair.Guest.ViewModel.CanRoll);
    }

    [Fact]
    public async Task Ход_ведущего_приходит_гостю_снимком()
    {
        var pair = await SetupAsync();
        var move = pair.Host.ViewModel.Game.GetLegalMoves()[0];

        var result = pair.Host.ViewModel.PlayMove(move);
        await Pump(pair.Host, pair.Guest);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(pair.Host.ViewModel.Game.Board, pair.Guest.ViewModel.Game.Board);
        Assert.Equal(pair.Host.ViewModel.Game.RemainingDice, pair.Guest.ViewModel.Game.RemainingDice);
    }

    [Fact]
    public async Task Ход_ведущего_в_длинных_нардах_приходит_гостю_снимком()
    {
        var pair = await SetupAsync(NardyVariant.Long);
        var move = pair.Host.ViewModel.Game.GetLegalMoves()[0];

        var result = pair.Host.ViewModel.PlayMove(move);
        await Pump(pair.Host, pair.Guest);

        Assert.True(result.IsSuccess, result.Error);
        Assert.False(pair.Guest.ViewModel.IsNetworkDisconnected);
        Assert.Equal(pair.Host.ViewModel.Game.Board, pair.Guest.ViewModel.Game.Board);
        Assert.Equal(pair.Host.ViewModel.Game.RemainingDice, pair.Guest.ViewModel.Game.RemainingDice);
    }

    [Fact]
    public async Task Гость_не_может_ходить_в_чужую_очередь()
    {
        var pair = await SetupAsync();
        var result = pair.Guest.ViewModel.PlayMove(Move.Pass());

        Assert.False(result.IsSuccess);
        Assert.False(pair.Guest.ViewModel.CanPass);
    }

    [Fact]
    public async Task Пока_ведущий_не_закончил_ход_гость_ждёт()
    {
        var pair = await SetupAsync();
        await PlayHostTurnUntilAwaitingAsync(pair);

        Assert.False(pair.Guest.ViewModel.IsHumanTurnActive);
        Assert.False(pair.Guest.ViewModel.CanPass);
        Assert.Equal("Ход соперника.", pair.Guest.ViewModel.TurnHintText);
    }

    [Fact]
    public async Task После_окончания_хода_ведущего_гость_получает_свои_кубики()
    {
        var pair = await SetupAsync();
        await PlayHostTurnUntilAwaitingAsync(pair);

        pair.Host.ViewModel.EndTurn();
        await Pump(pair.Host, pair.Guest);

        Assert.Equal(PlayerColor.Black, pair.Guest.ViewModel.Game.CurrentPlayer);
        Assert.NotNull(pair.Guest.ViewModel.Game.Dice);
        Assert.True(pair.Guest.ViewModel.IsHumanTurnActive);
        Assert.False(pair.Guest.ViewModel.CanEndTurn);
    }

    [Fact]
    public async Task Ход_гостя_отправляется_запросом_и_применяется_после_снимка()
    {
        var pair = await SetupAsync();
        await PlayHostTurnUntilAwaitingAsync(pair);
        pair.Host.ViewModel.EndTurn();
        await Pump(pair.Host, pair.Guest);
        var move = pair.Guest.ViewModel.Game.GetLegalMoves()[0];
        var before = pair.Guest.ViewModel.Game.Board;

        var result = pair.Guest.ViewModel.PlayMove(move);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(before, pair.Guest.ViewModel.Game.Board);

        await Pump(pair.Host, pair.Guest);

        Assert.NotEqual(before, pair.Host.ViewModel.Game.Board);
        Assert.Equal(pair.Host.ViewModel.Game.Board, pair.Guest.ViewModel.Game.Board);
        Assert.False(pair.Guest.ViewModel.IsNetworkRequestPending);
    }

    [Fact]
    public async Task Гость_завершает_свой_ход_запросом_ведущему()
    {
        var pair = await SetupAsync();
        await PlayHostTurnUntilAwaitingAsync(pair);
        pair.Host.ViewModel.EndTurn();
        await Pump(pair.Host, pair.Guest);
        var guard = 0;
        while (!pair.Guest.ViewModel.CanEndTurn && guard++ < 20)
        {
            var legal = pair.Guest.ViewModel.Game.GetLegalMoves();
            var result = pair.Guest.ViewModel.PlayMove(legal[0]);
            Assert.True(result.IsSuccess, result.Error);
            await Pump(pair.Host, pair.Guest);
        }

        Assert.True(pair.Guest.ViewModel.CanEndTurn);
        pair.Guest.ViewModel.EndTurn();
        await Pump(pair.Host, pair.Guest);

        Assert.Equal(PlayerColor.White, pair.Guest.ViewModel.Game.CurrentPlayer);
        Assert.False(pair.Guest.ViewModel.CanEndTurn);
    }

    [Fact]
    public async Task Ведущий_отклоняет_запрос_не_в_свою_очередь()
    {
        var pair = await SetupAsync();

        pair.HostService.RaiseMoveRequested(new[] { new NetworkMove { From = 1, To = 2, Die = 1 } });
        pair.Host.Dispatcher.RunAll();
        await Pump(pair.Host);

        Assert.Contains("Сейчас не ваш ход.", pair.HostService.Rejections);
    }

    [Fact]
    public async Task Отказ_ведущего_показывается_гостю()
    {
        var pair = await SetupAsync();
        await PlayHostTurnUntilAwaitingAsync(pair);
        pair.Host.ViewModel.EndTurn();
        await Pump(pair.Host, pair.Guest);
        pair.Guest.ViewModel.PlayMove(pair.Guest.ViewModel.Game.GetLegalMoves()[0]);
        pair.GuestService.RaiseRequestRejected("Ход отклонён хостом.");
        await Pump(pair.Guest);

        Assert.Equal("Ход отклонён хостом.", pair.Guest.ViewModel.StatusText);
        Assert.False(pair.Guest.ViewModel.IsNetworkRequestPending);
    }

    [Fact]
    public async Task Обрыв_связи_помечает_партию_и_показывает_баннер()
    {
        var pair = await SetupAsync();

        pair.GuestService.RaiseDisconnected("Соединение потеряно.");
        await Pump(pair.Guest);

        Assert.True(pair.Guest.ViewModel.IsNetworkDisconnected);
        Assert.Equal("Соединение потеряно.", pair.Guest.ViewModel.NetworkDisconnectText);
        Assert.Equal("Соединение потеряно.", pair.Guest.ViewModel.StatusText);
    }

    [Fact]
    public async Task Техническая_английская_ошибка_обрыва_заменяется_понятным_текстом()
    {
        var pair = await SetupAsync();

        pair.GuestService.RaiseDisconnected("Unable to read data from the transport connection.");
        await Pump(pair.Guest);

        Assert.True(pair.Guest.ViewModel.IsNetworkDisconnected);
        Assert.Equal("Связь с соперником потеряна.", pair.Guest.ViewModel.NetworkDisconnectText);
        Assert.Equal("Связь с соперником потеряна.", pair.Guest.ViewModel.StatusText);
    }

    [Fact]
    public async Task Возврат_на_главную_закрывает_сетевую_сессию()
    {
        var pair = await SetupAsync();

        pair.Host.ViewModel.OpenHomeCommand.Execute(null);
        await Pump(pair.Host);

        Assert.True(pair.Host.ViewModel.IsHomeOpen);
        Assert.False(pair.Host.ViewModel.IsNetworkGame);
        Assert.True(pair.HostService.LeaveCalls >= 1);
    }

    [Fact]
    public async Task Новая_партия_в_сети_не_запускает_ИИ()
    {
        var pair = await SetupAsync();

        pair.Host.ViewModel.NewGame();

        Assert.True(pair.Host.ViewModel.IsNetworkGame);
        Assert.False(pair.Host.ViewModel.IsAiThinking);
    }

    [Fact]
    public async Task Гость_получает_номер_броска_ведущего()
    {
        var pair = await SetupAsync();

        Assert.Equal(pair.Host.ViewModel.Board.RollId, pair.Guest.ViewModel.Board.RollId);
    }

    [Fact]
    public async Task Снимок_после_шага_ведущего_сохраняет_номер_броска_гостя()
    {
        var pair = await SetupAsync();
        var rollId = pair.Guest.ViewModel.Board.RollId;
        var move = pair.Host.ViewModel.Game.GetLegalMoves()[0];

        var result = pair.Host.ViewModel.PlayMove(move);
        await Pump(pair.Host, pair.Guest);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(rollId, pair.Guest.ViewModel.Board.RollId);
    }

    [Fact]
    public async Task В_свой_ход_гость_помечает_бросок_как_человеческий()
    {
        var pair = await SetupAsync();
        await PlayHostTurnUntilAwaitingAsync(pair);

        pair.Host.ViewModel.EndTurn();
        await Pump(pair.Host, pair.Guest);

        Assert.True(pair.Guest.ViewModel.Board.RollByHuman);
    }

    [Fact]
    public async Task Ведущий_отменяет_последний_шаг_и_гость_видит_откат()
    {
        var pair = await SetupAsync();
        var before = pair.Host.ViewModel.Game.Board;
        pair.Host.ViewModel.PlayMove(pair.Host.ViewModel.Game.GetLegalMoves()[0]);
        await Pump(pair.Host, pair.Guest);
        Assert.True(pair.Host.ViewModel.CanUndo);

        pair.Host.ViewModel.Undo();
        await Pump(pair.Host, pair.Guest);

        Assert.Equal(before, pair.Host.ViewModel.Game.Board);
        Assert.Equal(before, pair.Guest.ViewModel.Game.Board);
        Assert.Equal(pair.Host.ViewModel.Game.RemainingDice, pair.Guest.ViewModel.Game.RemainingDice);
    }

    [Fact]
    public async Task Гость_отменяет_свой_шаг_через_запрос_ведущему()
    {
        var pair = await SetupAsync();
        await PlayHostTurnUntilAwaitingAsync(pair);
        pair.Host.ViewModel.EndTurn();
        await Pump(pair.Host, pair.Guest);
        var before = pair.Guest.ViewModel.Game.Board;
        pair.Guest.ViewModel.PlayMove(pair.Guest.ViewModel.Game.GetLegalMoves()[0]);
        await Pump(pair.Host, pair.Guest);
        Assert.True(pair.Guest.ViewModel.CanUndo);

        pair.Guest.ViewModel.Undo();
        await Pump(pair.Host, pair.Guest);

        Assert.Equal(1, pair.GuestService.UndoRequests);
        Assert.Equal(before, pair.Guest.ViewModel.Game.Board);
        Assert.Equal(before, pair.Host.ViewModel.Game.Board);
    }

    private static Board LastCheckerPosition() =>
        Board.CreateEmpty()
            .WithHome(PlayerColor.White, 14)
            .WithPoint(Point.FromNumber(1), PlayerColor.White, 1)
            .WithPoint(Point.FromNumber(13), PlayerColor.Black, 15);

    private static async Task FinishHostGameAsync(Pair pair)
    {
        pair.Host.ViewModel.LoadPosition(LastCheckerPosition(), PlayerColor.White, Dice.Of(1, 2));
        var result = pair.Host.ViewModel.PlayMove(pair.Host.ViewModel.Game.GetLegalMoves()[0]);
        Assert.True(result.IsSuccess, result.Error);
        await Pump(pair.Host, pair.Guest);
    }

    [Fact]
    public async Task Ведущий_запускает_новую_партию_в_той_же_комнате()
    {
        var pair = await SetupAsync();
        await FinishHostGameAsync(pair);
        Assert.True(pair.Host.ViewModel.IsGameOver && pair.Guest.ViewModel.IsGameOver);

        pair.Host.ViewModel.NewGame();
        await Pump(pair.Host, pair.Guest);

        Assert.False(pair.Host.ViewModel.IsGameOver);
        Assert.True(pair.Host.ViewModel.IsNetworkHost);
        Assert.True(pair.HostService.IsHosting);
        Assert.Equal(0, pair.HostService.LeaveCalls);
        Assert.Equal(new ShortRules().CreateInitialBoard(), pair.Host.ViewModel.Game.Board);
        Assert.False(pair.Guest.ViewModel.IsGameOver);
        Assert.True(pair.Guest.ViewModel.IsNetworkGuest);
        Assert.Equal(pair.Host.ViewModel.Game.Board, pair.Guest.ViewModel.Game.Board);
        Assert.Equal(pair.Host.ViewModel.Game.CurrentPlayer, pair.Guest.ViewModel.Game.CurrentPlayer);
        Assert.Equal(pair.Host.ViewModel.Game.Dice, pair.Guest.ViewModel.Game.Dice);
        Assert.Equal(0, pair.GuestService.LeaveCalls);
        Assert.Single(pair.Guest.ViewModel.PipHistory);
    }

    [Fact]
    public async Task После_окончания_партии_новую_может_запустить_только_ведущий()
    {
        var pair = await SetupAsync();
        await FinishHostGameAsync(pair);

        Assert.True(pair.Host.ViewModel.CanStartNewGame);
        Assert.False(pair.Guest.ViewModel.CanStartNewGame);
        Assert.True(pair.Host.ViewModel.HasPrimaryAction);
        Assert.False(pair.Guest.ViewModel.HasPrimaryAction);

        pair.Guest.ViewModel.NewGame();
        await Pump(pair.Host, pair.Guest);

        Assert.True(pair.Guest.ViewModel.IsGameOver);
        Assert.Equal("Новую партию в комнате начинает ведущий.", pair.Guest.ViewModel.StatusText);
    }

    [Fact]
    public async Task Гость_видит_ожидание_новой_партии_и_кнопку_новой_партии_у_ведущего()
    {
        var pair = await SetupAsync();
        await FinishHostGameAsync(pair);

        Assert.False(pair.Guest.ViewModel.IsNetworkHost);
        Assert.Contains("CanStartNewGame", File.ReadAllText(Path.Combine(RepoRoot(), "src", "Nardy.App", "Views", "GameScreen.axaml")));
        Assert.Contains("Ведущий может начать новую партию", File.ReadAllText(Path.Combine(RepoRoot(), "src", "Nardy.App", "Views", "GameScreen.axaml")));
    }

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "NardyEngine.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Не найден корень репозитория.");
    }
}
