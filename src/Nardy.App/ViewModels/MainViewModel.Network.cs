using System.Globalization;
using Nardy.App.Services.Network;

namespace Nardy.App.ViewModels;

/// <summary>Сетевая партия по Wi-Fi: ведущий — Белые и арбитр, гость — Чёрные; гость играет по снимкам ведущего.</summary>
public sealed partial class MainViewModel
{
    private const string NetworkOpponentTurnText = "Ход соперника.";
    private const string NetworkMoveSentText = "Ход отправлен сопернику…";
    private const string NetworkEndTurnSentText = "Завершение хода отправлено…";
    private const string NetworkDisconnectedText = "Связь с соперником потеряна.";

    private enum NetworkRole
    {
        None,
        Host,
        Guest,
    }

    private NetworkRole _networkRole = NetworkRole.None;
    private bool _networkRequestPending;
    private bool _networkDisconnected;
    private bool _processingRemoteMove;
    private string _networkDisconnectText = string.Empty;
    private readonly List<NetworkMove> _networkTurnMoves = new();

    /// <summary>Идёт сетевая партия по Wi-Fi.</summary>
    public bool IsNetworkGame => _networkRole != NetworkRole.None;

    /// <summary>Эта машина — ведущий сетевой партии (Белые).</summary>
    public bool IsNetworkHost => _networkRole == NetworkRole.Host;

    /// <summary>Эта машина — гость сетевой партии (Чёрные).</summary>
    public bool IsNetworkGuest => _networkRole == NetworkRole.Guest;

    /// <summary>Гость отправил запрос хода и ждёт ответа ведущего.</summary>
    public bool IsNetworkRequestPending => _networkRequestPending;

    /// <summary>Связь с соперником потеряна.</summary>
    public bool IsNetworkDisconnected => _networkDisconnected;

    /// <summary>Текст причины обрыва связи.</summary>
    public string NetworkDisconnectText => _networkDisconnectText;

    private void SubscribeNetwork()
    {
        _network.JoinRequested += name => _dispatcher.Post(() => OnNetworkJoinRequested(name));
        _network.RoomsChanged += () => _dispatcher.Post(RefreshNetworkRooms);
        _network.StateReceived += snapshot => _dispatcher.Post(() => OnNetworkStateReceived(snapshot));
        _network.RequestRejected += error => _dispatcher.Post(() => OnNetworkRequestRejected(error));
        _network.Disconnected += reason => _dispatcher.Post(() => OnNetworkDisconnected(reason));
        _network.MoveRequested += moves => _dispatcher.Post(() => OnNetworkMoveRequested(moves));
        _network.EndTurnRequested += () => _dispatcher.Post(OnNetworkEndTurnRequested);
        _network.UndoRequested += () => _dispatcher.Post(OnNetworkUndoRequested);
    }

    private void PrepareNetworkHostGame()
    {
        _colorDrawOpen = false;
        _colorDrawStage = ColorDrawStage.Hidden;
        RaiseColorDrawChanged();
        _gameVersion++;
        _rollId++;
        _isAiThinking = false;
        OnPropertyChanged(nameof(IsAiThinking));
        _awaitingEndTurn = false;
        ClearSelection();
        ResetDiceStats();
        ResetMentor();
        ResetProgress();
        _turnStart = null;
        _turnSteps.Clear();
        _lastMovePoints.Clear();
        _lastMoveArrows.Clear();
        _plannedAiArrows = Array.Empty<HintArrow>();
        ResetMoveLog();
        _lastMover = null;
        _movesPlayed = 0;
        _hitsWhite = 0;
        _hitsBlack = 0;
        _openingPending = false;
        _openingNote = null;
        _networkTurnMoves.Clear();
        _networkRequestPending = false;
        _networkDisconnected = false;
        _networkDisconnectText = string.Empty;
        _gameFriendMode = false;
        _networkRole = NetworkRole.Host;
        _human = PlayerColor.White;
        _ai = PlayerColor.Black;
        _turnActor = PlayerColor.White;
        _selector = null;
        var variant = SelectedVariant.Variant;
        var rules = _rulesFactory.Create(variant);
        _diceRandom = _randomFactory.CreateDice();
        _aiRandom = _randomFactory.Create();

        Dice dice;
        do
        {
            dice = Dice.Roll(_diceRandom);
        }
        while (dice.IsDouble);

        _openingDice = dice;
        // Ведущий по протоколу — Белые и всегда ходит первым; розыгрыш первого хода в сетевой партии не нужен.
        var first = PlayerColor.White;
        _game = new GameState(rules, first);
        _gameStartedAt = _time.GetUtcNow();
        _previousBoard = _game.Board;
        _previousBarOpponent = 0;
        var rolled = _game.Roll(dice);
        if (rolled.IsFailure)
        {
            StatusText = rolled.Error;
            Refresh();
            RefreshNetworkGameState();
            return;
        }

        MainViewModelLog.GameStarted(_logger, variant.Name, "Игра по Wi-Fi (ведущий)", ColorTitles[_human]);
        BeginNetworkTurnWithDice(dice, first, broadcast: false);
        RefreshNetworkGameState();
    }

    private void CancelPreparedNetworkHost()
    {
        _networkRole = NetworkRole.None;
        _awaitingEndTurn = false;
        _networkRequestPending = false;
        _selector = null;
        Refresh();
        RefreshNetworkGameState();
    }

    /// <summary>Запускает следующую партию в уже открытой комнате и отправляет её состояние гостю.</summary>
    private void StartNetworkRematch()
    {
        PrepareNetworkHostGame();
        BroadcastNetworkState();
    }

    private bool StartNetworkGuest(NetworkGameSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var variant = Enumeration.FromName<NardyVariant>(snapshot.Variant);
        if (variant.IsFailure)
        {
            _networkErrorText = "Ведущий прислал неизвестный вариант нард.";
            return false;
        }

        var rules = _rulesFactory.Create(variant.Value);
        var restored = snapshot.Restore(rules);
        if (restored.IsFailure)
        {
            _networkErrorText = restored.Error;
            return false;
        }

        if (SelectedVariant.Variant != variant.Value)
        {
            SelectedVariant = Variants.First(option => option.Variant == variant.Value);
        }

        _colorDrawOpen = false;
        _colorDrawStage = ColorDrawStage.Hidden;
        RaiseColorDrawChanged();
        _gameVersion++;
        _rollId++;
        _isAiThinking = false;
        OnPropertyChanged(nameof(IsAiThinking));
        _gameFriendMode = false;
        _networkRole = NetworkRole.Guest;
        _human = PlayerColor.Black;
        _ai = PlayerColor.White;
        _selector = null;
        _openingPending = false;
        _openingDice = null;
        _openingNote = null;
        _diceRandom = _randomFactory.CreateDice();
        _aiRandom = _randomFactory.Create();
        _turnStart = null;
        _turnSteps.Clear();
        _gameStartedAt = _time.GetUtcNow();
        ResetDiceStats();
        ResetMentor();
        ResetProgress();
        return ApplyNetworkSnapshot(snapshot);
    }

    private void BeginNetworkTurnWithDice(Dice dice, PlayerColor player, bool broadcast)
    {
        _networkTurnMoves.Clear();
        _turnSteps.Clear();
        _rollId++;
        _rollByHuman = player == _human;
        CountRoll(player, dice);
        _turnStart = new TurnStart(
            _game.Board,
            dice,
            _lastMovePoints.ToArray(),
            _lastMoveArrows.ToArray(),
            _lastMover,
            _movesPlayed,
            _hitsWhite,
            _hitsBlack,
            player);
        ClearSelection();
        _awaitingEndTurn = false;
        _turnActor = player;
        if (player == _human)
        {
            StatusText = _game.GetLegalMoves().Count == 0
                ? "Ходов нет: нажмите «Пропустить ход»."
                : "Выберите шашку.";
        }
        else
        {
            StatusText = NetworkOpponentTurnText;
        }

        Refresh();
        RefreshNetworkGameState();
        if (broadcast)
        {
            BroadcastNetworkState();
        }
    }

    private void StartNetworkTurnOnHost()
    {
        if (_game.Status.IsFinished)
        {
            StatusText = FinishedText();
            Refresh();
            BroadcastNetworkState();
            return;
        }

        var player = _game.CurrentPlayer;
        var rolled = _game.Roll(_diceRandom);
        if (rolled.IsFailure)
        {
            StatusText = rolled.Error;
            Refresh();
            BroadcastNetworkState();
            return;
        }

        BeginNetworkTurnWithDice(rolled.Value, player, broadcast: true);
    }

    private NetworkGameSnapshot BuildNetworkSnapshot()
    {
        var white = _human == PlayerColor.White ? _humanDice : _opponentDice;
        var black = _human == PlayerColor.White ? _opponentDice : _humanDice;
        return new NetworkGameSnapshot
        {
            Variant = SelectedVariant.Variant.Name,
            CurrentPlayer = _game.CurrentPlayer.Name,
            TurnActor = (_turnStart?.Actor ?? _game.CurrentPlayer).Name,
            RollId = _rollId,
            Board = NetworkBoardCodec.Encode(_game.Board),
            TurnStartBoard = NetworkBoardCodec.Encode(_turnStart?.Board ?? _game.Board),
            TurnStartDice = _turnStart?.Dice is { } dice ? new[] { dice.First, dice.Second } : null,
            TurnMoves = _networkTurnMoves.ToList(),
            AwaitingEndTurn = _awaitingEndTurn,
            MoveLog = _moveLog.ToList(),
            MovesPlayed = _movesPlayed,
            HitsWhite = _hitsWhite,
            HitsBlack = _hitsBlack,
            LastMovePoints = _lastMovePoints.ToList(),
            LastMover = _lastMover?.Name,
            WhiteRolls = white.Rolls,
            WhiteDoubles = white.Doubles,
            WhitePips = white.Pips,
            BlackRolls = black.Rolls,
            BlackDoubles = black.Doubles,
            BlackPips = black.Pips,
        };
    }

    private void BroadcastNetworkState()
    {
        if (!IsNetworkHost)
        {
            return;
        }

        var snapshot = BuildNetworkSnapshot();
        _ = SendNetworkStateAsync(snapshot);
    }

    private async Task SendNetworkStateAsync(NetworkGameSnapshot snapshot)
    {
        try
        {
            var result = await _network.SendStateAsync(snapshot).ConfigureAwait(true);
            if (result.IsFailure)
            {
                MarkNetworkDisconnected(result.Error);
            }
        }
        catch (Exception ex)
        {
            MainViewModelLog.NetworkCleanupFailed(_logger, ex.Message);
            MarkNetworkDisconnected(ex.Message);
        }
    }

    private void OnNetworkStateReceived(NetworkGameSnapshot snapshot)
    {
        if (IsNetworkGuest)
        {
            ApplyNetworkSnapshot(snapshot);
        }
    }

    private bool ApplyNetworkSnapshot(NetworkGameSnapshot snapshot)
    {
        var variant = Enumeration.FromName<NardyVariant>(snapshot.Variant);
        if (variant.IsFailure)
        {
            MarkNetworkDisconnected("Ведущий прислал неизвестный вариант нард.");
            return false;
        }

        if (SelectedVariant.Variant != variant.Value)
        {
            SelectedVariant = Variants.First(option => option.Variant == variant.Value);
        }

        var rules = _rulesFactory.Create(variant.Value);
        var restored = snapshot.Restore(rules);
        if (restored.IsFailure)
        {
            MarkNetworkDisconnected("Некорректное состояние партии от ведущего.");
            return false;
        }

        var startsNewGame = _game.Status.IsFinished && !restored.Value.Status.IsFinished;
        _game = restored.Value;
        if (startsNewGame)
        {
            _gameVersion++;
            _gameStartedAt = _time.GetUtcNow();
            ResetProgress();
        }

        _turnActor = NetworkGameSnapshot.ParsePlayer(string.IsNullOrWhiteSpace(snapshot.TurnActor) ? snapshot.CurrentPlayer : snapshot.TurnActor).Value;
        _networkRole = NetworkRole.Guest;
        _human = PlayerColor.Black;
        _ai = PlayerColor.White;
        _gameFriendMode = false;
        _selector = null;
        _isAiThinking = false;
        OnPropertyChanged(nameof(IsAiThinking));
        _awaitingEndTurn = snapshot.AwaitingEndTurn && _turnActor == _human;
        _networkRequestPending = false;
        _networkDisconnected = false;
        _networkDisconnectText = string.Empty;
        _turnSteps.Clear();
        _networkTurnMoves.Clear();
        _networkTurnMoves.AddRange(snapshot.TurnMoves);
        _lastMovePoints.Clear();
        _lastMovePoints.AddRange(snapshot.LastMovePoints);
        _lastMover = null;
        if (!string.IsNullOrWhiteSpace(snapshot.LastMover))
        {
            var mover = NetworkGameSnapshot.ParsePlayer(snapshot.LastMover);
            if (mover.IsSuccess)
            {
                _lastMover = mover.Value;
            }
        }

        _lastMoveArrows.Clear();
        _pendingHumanMoves.Clear();
        _moveLog.Clear();
        foreach (var line in snapshot.MoveLog)
        {
            _moveLog.Add(line);
        }

        OnPropertyChanged(nameof(HasMoveLog));
        OnPropertyChanged(nameof(MoveLog));
        _movesPlayed = snapshot.MovesPlayed;
        _hitsWhite = snapshot.HitsWhite;
        _hitsBlack = snapshot.HitsBlack;
        if (_human == PlayerColor.White)
        {
            _humanDice.Set(snapshot.WhiteRolls, snapshot.WhiteDoubles, snapshot.WhitePips);
            _opponentDice.Set(snapshot.BlackRolls, snapshot.BlackDoubles, snapshot.BlackPips);
        }
        else
        {
            _humanDice.Set(snapshot.BlackRolls, snapshot.BlackDoubles, snapshot.BlackPips);
            _opponentDice.Set(snapshot.WhiteRolls, snapshot.WhiteDoubles, snapshot.WhitePips);
        }

        _previousBoard = _game.Board;
        _previousBarOpponent = _game.Board.BarCount(_game.CurrentPlayer.Opponent());
        _turnStart = null;
        ClearSelection();
        ClearHint();
        ResetMentor();
        // Номер броска приходит от ведущего: снимок после шага в том же ходе не должен запускать бросок заново.
        if (snapshot.RollId > 0)
        {
            _rollId = snapshot.RollId;
        }
        else if (snapshot.TurnMoves.Count == 0 && _game.Dice is not null)
        {
            // Старый ведущий без номера броска: новый бросок узнаём по пустому списку шагов хода.
            _rollId++;
        }

        _rollByHuman = _turnActor == _human;
        if (_game.Status.IsFinished)
        {
            StatusText = FinishedText();
        }
        else if (_awaitingEndTurn)
        {
            StatusText = EndTurnHintText + ".";
        }
        else if (_turnActor == _human && _game.CurrentPlayer == _human && _game.Dice is not null)
        {
            StatusText = _game.GetLegalMoves().Count == 0
                ? "Ходов нет: нажмите «Пропустить ход»."
                : "Выберите шашку.";
        }
        else
        {
            StatusText = NetworkOpponentTurnText;
        }

        Refresh();
        RefreshNetworkGameState();
        return true;
    }

    private void OnNetworkRequestRejected(string error)
    {
        if (IsNetworkGame && IsNetworkGuest)
        {
            _networkRequestPending = false;
            StatusText = error;
            Refresh();
            RefreshNetworkGameState();
            return;
        }

        _networkErrorText = error;
        RefreshNetworkLobby();
    }

    private void OnNetworkDisconnected(string reason)
    {
        if (IsNetworkGame)
        {
            MarkNetworkDisconnected(string.IsNullOrWhiteSpace(reason) ? NetworkDisconnectedText : reason);
            return;
        }

        if (IsNetworkLobbyOpen)
        {
            _networkErrorText = FriendlyDisconnectText(reason);
            _networkStatusText = "Связь потеряна.";
            _isNetworkJoinRequestVisible = false;
            _pendingGuestName = string.Empty;
            RefreshNetworkLobby();
        }
    }

    private static string FriendlyDisconnectText(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return NetworkDisconnectedText;
        }

        foreach (var symbol in reason)
        {
            if (symbol is >= 'А' and <= 'я' or 'Ё' or 'ё')
            {
                return reason;
            }
        }

        // Сетевые исключения .NET приходят на английском: игроку показываем понятную причину.
        return NetworkDisconnectedText;
    }

    private void MarkNetworkDisconnected(string reason)
    {
        _networkDisconnected = true;
        _networkDisconnectText = FriendlyDisconnectText(reason);
        _networkRequestPending = false;
        if (IsNetworkGame)
        {
            StatusText = _networkDisconnectText;
            Refresh();
            RefreshNetworkGameState();
        }
    }

    private void OnNetworkMoveRequested(IReadOnlyList<NetworkMove> networkMoves)
    {
        if (!IsNetworkHost)
        {
            return;
        }

        if (_game.Status.IsFinished)
        {
            _ = RejectNetworkRequestAsync("Партия уже завершена.");
            return;
        }

        if (_awaitingEndTurn || _game.CurrentPlayer != _ai)
        {
            _ = RejectNetworkRequestAsync("Сейчас не ваш ход.");
            return;
        }

        var moves = new List<Move>(networkMoves.Count);
        foreach (var networkMove in networkMoves)
        {
            var move = networkMove.ToMove();
            if (move.IsNone)
            {
                _ = RejectNetworkRequestAsync("Некорректный ход.");
                return;
            }

            moves.Add(move);
        }

        var validation = ValidateNetworkMoveChain(moves);
        if (validation.IsFailure)
        {
            _ = RejectNetworkRequestAsync(validation.Error);
            return;
        }

        _turnActor = _game.CurrentPlayer;
        _processingRemoteMove = true;
        MoveResult result;
        try
        {
            result = PlaySteps(moves);
        }
        finally
        {
            _processingRemoteMove = false;
        }

        if (!result.IsSuccess)
        {
            _ = RejectNetworkRequestAsync(result.Error);
        }
    }

    private Result ValidateNetworkMoveChain(IReadOnlyList<Move> moves)
    {
        if (_turnStart is not { } turnStart)
        {
            return Result.Fail("Ход уже завершён.");
        }

        var simulation = new GameState(_game.Rules, turnStart.Board, turnStart.Actor);
        var rolled = simulation.Roll(turnStart.Dice);
        if (rolled.IsFailure)
        {
            return Result.Fail(rolled.Error);
        }

        foreach (var previous in _networkTurnMoves)
        {
            var applied = simulation.ApplyMove(previous.ToMove());
            if (!applied.IsSuccess)
            {
                return Result.Fail("Состояние хода рассинхронизировано.");
            }
        }

        foreach (var move in moves)
        {
            var applied = simulation.ApplyMove(move);
            if (!applied.IsSuccess)
            {
                return Result.Fail(applied.Error);
            }
        }

        return Result.Ok();
    }

    private async Task RejectNetworkRequestAsync(string error)
    {
        try
        {
            await _network.SendRequestRejectedAsync(error).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            MainViewModelLog.NetworkCleanupFailed(_logger, ex.Message);
            MarkNetworkDisconnected(ex.Message);
        }
    }

    private void OnNetworkEndTurnRequested()
    {
        if (!IsNetworkHost)
        {
            return;
        }

        if (!_awaitingEndTurn || _turnActor != _ai)
        {
            _ = RejectNetworkRequestAsync("Сейчас не ваш ход.");
            return;
        }

        HostCompleteNetworkTurn();
    }

    private void OnNetworkUndoRequested()
    {
        if (!IsNetworkHost)
        {
            return;
        }

        if (_game.Status.IsFinished || _turnActor != _ai || _networkTurnMoves.Count == 0 || _turnSteps.Count == 0)
        {
            _ = RejectNetworkRequestAsync("Сейчас шаг отменить нельзя.");
            return;
        }

        if (!UndoLastLocalStep())
        {
            _ = RejectNetworkRequestAsync("Сейчас шаг отменить нельзя.");
            return;
        }

        StatusText = "Соперник отменил шаг.";
        Refresh();
        BroadcastNetworkState();
    }

    private void RequestNetworkUndo()
    {
        if (_networkRequestPending)
        {
            return;
        }

        _networkRequestPending = true;
        StatusText = "Отмена шага отправлена…";
        Refresh();
        RefreshNetworkGameState();
        _ = SendNetworkUndoRequestAsync();
    }

    private async Task SendNetworkUndoRequestAsync()
    {
        try
        {
            var result = await _network.SendUndoRequestAsync().ConfigureAwait(true);
            if (result.IsFailure)
            {
                _networkRequestPending = false;
                StatusText = result.Error;
                Refresh();
                RefreshNetworkGameState();
            }
        }
        catch (Exception ex)
        {
            MainViewModelLog.NetworkCleanupFailed(_logger, ex.Message);
            MarkNetworkDisconnected(ex.Message);
        }
    }

    private void HostCompleteNetworkTurn()
    {
        if (!_awaitingEndTurn)
        {
            return;
        }

        _awaitingEndTurn = false;
        _reviewText = null;
        AppendHumanMoveLog();
        _turnStart = null;
        StartNetworkTurnOnHost();
    }

    private MoveResult RequestNetworkMove(IReadOnlyList<Move> steps)
    {
        if (_networkRequestPending)
        {
            return MoveResult.Failure(steps[0], "Ход уже отправлен сопернику.");
        }

        var moves = steps.Select(NetworkMove.FromMove).ToList();
        _networkRequestPending = true;
        StatusText = NetworkMoveSentText;
        Refresh();
        RefreshNetworkGameState();
        _ = SendNetworkMoveRequestAsync(moves);
        return MoveResult.Success(steps[^1], false, false);
    }

    private async Task SendNetworkMoveRequestAsync(IReadOnlyList<NetworkMove> moves)
    {
        try
        {
            var result = await _network.SendMoveRequestAsync(moves).ConfigureAwait(true);
            if (result.IsFailure)
            {
                _networkRequestPending = false;
                StatusText = result.Error;
                Refresh();
                RefreshNetworkGameState();
            }
        }
        catch (Exception ex)
        {
            MainViewModelLog.NetworkCleanupFailed(_logger, ex.Message);
            MarkNetworkDisconnected(ex.Message);
        }
    }

    private async Task SendNetworkEndTurnRequestAsync()
    {
        try
        {
            var result = await _network.SendEndTurnRequestAsync().ConfigureAwait(true);
            if (result.IsFailure)
            {
                _networkRequestPending = false;
                StatusText = result.Error;
                Refresh();
                RefreshNetworkGameState();
            }
        }
        catch (Exception ex)
        {
            MainViewModelLog.NetworkCleanupFailed(_logger, ex.Message);
            MarkNetworkDisconnected(ex.Message);
        }
    }

    private void ResetNetworkSessionLocally()
    {
        _networkRole = NetworkRole.None;
        _networkRequestPending = false;
        _networkDisconnected = false;
        _networkDisconnectText = string.Empty;
        _networkTurnMoves.Clear();
        _turnSteps.Clear();
        _isNetworkJoinRequestVisible = false;
        _pendingGuestName = string.Empty;
        _isNetworkBusy = false;
        _isNetworkJoining = false;
        RefreshNetworkGameState();
        RefreshNetworkLobby();
    }

    private void RefreshNetworkGameState()
    {
        OnPropertyChanged(nameof(IsNetworkGame));
        OnPropertyChanged(nameof(IsNetworkHost));
        OnPropertyChanged(nameof(IsNetworkGuest));
        OnPropertyChanged(nameof(IsNetworkRequestPending));
        OnPropertyChanged(nameof(IsNetworkDisconnected));
        OnPropertyChanged(nameof(NetworkDisconnectText));
        OnPropertyChanged(nameof(IsAiMode));
        RefreshArena();
        RefreshTurn();
    }
}
