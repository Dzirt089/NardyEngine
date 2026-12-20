using Nardy.App.Services;
using Nardy.App.Services.Network;
using Nardy.App.Tests.Support;
using Nardy.App.ViewModels;

namespace Nardy.App.Tests;

public sealed class NetworkLobbyTests
{
    private static ViewModelFixture Fixture(FakeLanGameService service) =>
        new(ViewModelFixture.SeedWithoutDouble, networkService: service);

    private static ViewModelFixture OpenNetworkLobby(FakeLanGameService service)
    {
        var fixture = Fixture(service);
        fixture.ViewModel.OpenFriendGameCommand.Execute(null);
        fixture.ViewModel.OpenNetworkLobbyCommand.Execute(null);
        return fixture;
    }

    [Fact]
    public void Экран_WiFi_открывается_из_партии_с_другом_и_начинает_поиск()
    {
        var service = new FakeLanGameService();
        var fixture = OpenNetworkLobby(service);

        Assert.True(fixture.ViewModel.IsNetworkLobbyOpen);
        Assert.True(service.Watching);
        Assert.False(fixture.ViewModel.IsLobbyOpen);
    }

    [Fact]
    public void Возврат_с_экрана_WiFi_останавливает_поиск_и_открывает_лобби()
    {
        var service = new FakeLanGameService();
        var fixture = OpenNetworkLobby(service);

        fixture.ViewModel.BackFromNetworkCommand.Execute(null);
        fixture.Dispatcher.RunAll();

        Assert.False(fixture.ViewModel.IsNetworkLobbyOpen);
        Assert.True(fixture.ViewModel.IsLobbyOpen);
        Assert.False(service.Watching);
        Assert.True(service.LeaveCalls >= 1);
    }

    [Fact]
    public async Task Создание_комнаты_показывает_код_и_адрес()
    {
        var service = new FakeLanGameService();
        var fixture = OpenNetworkLobby(service);

        service.StartWatching();
        await Invoke(fixture, fixture.ViewModel.CreateRoomCommand);

        Assert.True(fixture.ViewModel.IsNetworkHosting);
        Assert.Equal("1234", fixture.ViewModel.HostRoomCodeText);
        Assert.Contains("1234", fixture.ViewModel.HostCodeLine);
        Assert.Contains("192.168.1.10:47820", fixture.ViewModel.HostAddressLine);
        Assert.Equal("Ожидание соперника…", fixture.ViewModel.NetworkStatusText);
    }

    [Fact]
    public async Task Запрос_гостя_показывается_и_принятие_запускает_партию()
    {
        var service = new FakeLanGameService();
        NetworkGameSnapshot? sent = null;
        service.OnAcceptGuest = snapshot =>
        {
            sent = snapshot;
            return Task.FromResult(Result.Ok());
        };
        var fixture = OpenNetworkLobby(service);
        await Invoke(fixture, fixture.ViewModel.CreateRoomCommand);
        service.RaiseJoinRequested("Гость");
        fixture.Dispatcher.RunAll();

        Assert.True(fixture.ViewModel.IsNetworkJoinRequestVisible);
        Assert.Contains("Гость", fixture.ViewModel.PendingGuestText);

        await Invoke(fixture, fixture.ViewModel.AcceptGuestCommand);

        Assert.NotNull(sent);
        Assert.True(fixture.ViewModel.IsArenaOpen);
        Assert.True(fixture.ViewModel.IsNetworkHost);
        Assert.True(fixture.ViewModel.IsNetworkGame);
        Assert.Equal(PlayerColor.White, fixture.ViewModel.HumanPlayer);
        Assert.NotNull(fixture.ViewModel.OpeningDice);
        Assert.Equal(sent!.CurrentPlayer, fixture.ViewModel.Game.CurrentPlayer.Name);
    }

    [Fact]
    public async Task Отказ_гостю_скрывает_запрос()
    {
        var service = new FakeLanGameService();
        var fixture = OpenNetworkLobby(service);
        await Invoke(fixture, fixture.ViewModel.CreateRoomCommand);
        service.RaiseJoinRequested("Гость");
        fixture.Dispatcher.RunAll();

        await Invoke(fixture, fixture.ViewModel.RejectGuestCommand);

        Assert.False(fixture.ViewModel.IsNetworkJoinRequestVisible);
    }

    [Fact]
    public async Task Подключение_к_выбранной_комнате_запускает_гостя()
    {
        var service = new FakeLanGameService
        {
            OnJoin = (_, _, _, _) => Task.FromResult(Result<NetworkGameSnapshot>.Ok(InitialSnapshot())),
        };
        var fixture = OpenNetworkLobby(service);
        service.AddRoom(new RoomInfo("4321", NardyVariant.Short.Name, "Хост", "192.168.1.20", 47820, DateTimeOffset.UtcNow));
        fixture.Dispatcher.RunAll();

        Assert.Single(fixture.ViewModel.NetworkRooms);
        Assert.NotNull(fixture.ViewModel.SelectedNetworkRoom);

        await Invoke(fixture, fixture.ViewModel.JoinRoomCommand);

        Assert.True(fixture.ViewModel.IsArenaOpen);
        Assert.True(fixture.ViewModel.IsNetworkGuest);
        Assert.Equal(PlayerColor.Black, fixture.ViewModel.HumanPlayer);
        Assert.False(fixture.ViewModel.CanRoll);
        Assert.False(service.Watching);
        Assert.Contains("Ход соперника", fixture.ViewModel.TurnHintText);
    }

    [Fact]
    public async Task Ручное_подключение_проверяет_порт_и_код()
    {
        var service = new FakeLanGameService();
        var fixture = OpenNetworkLobby(service);
        fixture.ViewModel.ManualAddress = "192.168.1.20";
        fixture.ViewModel.ManualPortText = "не число";
        fixture.ViewModel.ManualRoomCode = "1234";

        await Invoke(fixture, fixture.ViewModel.JoinManualCommand);

        Assert.Contains("Порт", fixture.ViewModel.NetworkErrorText);
        Assert.False(fixture.ViewModel.IsNetworkGame);
    }

    [Fact]
    public async Task Ошибка_подключения_показывается_на_экране()
    {
        var service = new FakeLanGameService
        {
            OnJoin = (_, _, _, _) => Task.FromResult(Result<NetworkGameSnapshot>.Fail("Неверный код комнаты.")),
        };
        var fixture = OpenNetworkLobby(service);
        fixture.ViewModel.ManualAddress = "192.168.1.20";
        fixture.ViewModel.ManualRoomCode = "0000";

        await Invoke(fixture, fixture.ViewModel.JoinManualCommand);

        Assert.Equal("Неверный код комнаты.", fixture.ViewModel.NetworkErrorText);
        Assert.False(fixture.ViewModel.IsNetworkGame);
    }

    [Fact]
    public void Кнопка_WiFi_есть_в_лобби_друга_и_экран_есть_в_окне()
    {
        var lobby = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Nardy.App", "Views", "LobbyView.axaml"));
        var screen = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Nardy.App", "Views", "GameScreen.axaml"));

        Assert.Contains("OpenNetworkLobbyButton", lobby);
        Assert.Contains("Играть по Wi-Fi", lobby);
        Assert.Contains("<local:NetworkLobbyView IsVisible=\"{Binding IsNetworkLobbyOpen}\"", screen);
        Assert.Contains("NetworkLostOverlay", screen);
        Assert.Contains("IsVisible=\"{Binding IsNetworkDisconnected}\"", screen);
    }

    [Fact]
    public async Task Комната_объявляется_именем_платформы()
    {
        var service = new FakeLanGameService();
        string? hostName = null;
        service.OnStartHosting = (_, name) =>
        {
            hostName = name;
            return Task.FromResult(Result.Ok());
        };
        var fixture = new ViewModelFixture(
            ViewModelFixture.SeedWithoutDouble,
            networkService: service,
            playerNames: new FixedPlayerNameProvider("BTK-W09"));
        fixture.ViewModel.OpenFriendGameCommand.Execute(null);
        fixture.ViewModel.OpenNetworkLobbyCommand.Execute(null);

        await Invoke(fixture, fixture.ViewModel.CreateRoomCommand);

        Assert.Equal("BTK-W09", hostName);
    }

    internal static NetworkGameSnapshot InitialSnapshot()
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

    internal static async Task Invoke(ViewModelFixture fixture, DelegateCommand command)
    {
        command.Execute(null);
        for (var i = 0; i < 50; i++)
        {
            fixture.Dispatcher.RunAll();
            await Task.Delay(5);
            fixture.Dispatcher.RunAll();
        }
    }

    private sealed class FixedPlayerNameProvider(string name) : IPlayerNameProvider
    {
        public string GetPlayerName() => name;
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
