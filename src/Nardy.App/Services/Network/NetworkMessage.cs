using System.Text.Json.Serialization;

namespace Nardy.App.Services.Network;

/// <summary>Типы сообщений протокола локальной игры.</summary>
public static class NetworkMessageTypes
{
    /// <summary>Гость просит подключиться к комнате.</summary>
    public const string JoinRequest = "join_request";

    /// <summary>Хост принял гостя и прислал стартовый снимок.</summary>
    public const string JoinAccepted = "join_accepted";

    /// <summary>Хост отклонил подключение.</summary>
    public const string JoinRejected = "join_rejected";

    /// <summary>Гость просит применить ход.</summary>
    public const string MoveRequest = "move_request";

    /// <summary>Гость просит завершить ход.</summary>
    public const string EndTurnRequest = "end_turn_request";

    /// <summary>Гость просит отменить последний шаг текущего хода.</summary>
    public const string UndoRequest = "undo_request";

    /// <summary>Хост присылает новый снимок состояния.</summary>
    public const string StateUpdate = "state_update";

    /// <summary>Хост отклонил запрос гостя.</summary>
    public const string RequestRejected = "request_rejected";

    /// <summary>Проверка связи.</summary>
    public const string Ping = "ping";

    /// <summary>Ответ на проверку связи.</summary>
    public const string Pong = "pong";

    /// <summary>Корректное завершение соединения.</summary>
    public const string Bye = "bye";
}

/// <summary>Одно TCP-сообщение локальной игры.</summary>
public sealed class NetworkMessage
{
    /// <summary>Тип сообщения из <see cref="NetworkMessageTypes"/>.</summary>
    public string? Type { get; set; }

    /// <summary>Версия протокола.</summary>
    public int Protocol { get; set; }

    /// <summary>Код комнаты (для подключения).</summary>
    public string? RoomCode { get; set; }

    /// <summary>Имя гостя или ведущего.</summary>
    public string? GuestName { get; set; }

    /// <summary>Имя ведущего (для объявления/подсказок).</summary>
    public string? HostName { get; set; }

    /// <summary>Вариант нард (short/long).</summary>
    public string? Variant { get; set; }

    /// <summary>TCP-порт ведущего (для объявления).</summary>
    public int TcpPort { get; set; }

    /// <summary>Текст отказа.</summary>
    public string? Error { get; set; }

    /// <summary>Снимок состояния для state_update/join_accepted.</summary>
    public NetworkGameSnapshot? State { get; set; }

    /// <summary>Запрошенные шаги хода.</summary>
    public List<NetworkMove>? Moves { get; set; }

    /// <summary>Создаёт сообщение-запрос подключения.</summary>
    /// <param name="roomCode">Код комнаты.</param>
    /// <param name="guestName">Имя гостя.</param>
    /// <returns>Сообщение.</returns>
    public static NetworkMessage CreateJoinRequest(string roomCode, string guestName) => new()
    {
        Type = NetworkMessageTypes.JoinRequest,
        Protocol = NetworkOptions.ProtocolVersion,
        RoomCode = roomCode,
        GuestName = guestName,
    };

    /// <summary>Создаёт сообщение о принятии гостя.</summary>
    /// <param name="state">Стартовый снимок.</param>
    /// <returns>Сообщение.</returns>
    public static NetworkMessage CreateJoinAccepted(NetworkGameSnapshot state) => new()
    {
        Type = NetworkMessageTypes.JoinAccepted,
        Protocol = NetworkOptions.ProtocolVersion,
        State = state,
    };

    /// <summary>Создаёт сообщение об отказе подключения.</summary>
    /// <param name="error">Причина.</param>
    /// <returns>Сообщение.</returns>
    public static NetworkMessage CreateJoinRejected(string error) => new()
    {
        Type = NetworkMessageTypes.JoinRejected,
        Protocol = NetworkOptions.ProtocolVersion,
        Error = error,
    };

    /// <summary>Создаёт запрос хода.</summary>
    /// <param name="moves">Шаги хода.</param>
    /// <returns>Сообщение.</returns>
    public static NetworkMessage CreateMoveRequest(IReadOnlyList<NetworkMove> moves) => new()
    {
        Type = NetworkMessageTypes.MoveRequest,
        Protocol = NetworkOptions.ProtocolVersion,
        Moves = moves.ToList(),
    };

    /// <summary>Создаёт запрос завершения хода.</summary>
    /// <returns>Сообщение.</returns>
    public static NetworkMessage CreateEndTurnRequest() => new()
    {
        Type = NetworkMessageTypes.EndTurnRequest,
        Protocol = NetworkOptions.ProtocolVersion,
    };

    /// <summary>Создаёт запрос отмены последнего шага хода.</summary>
    /// <returns>Сообщение.</returns>
    public static NetworkMessage CreateUndoRequest() => new()
    {
        Type = NetworkMessageTypes.UndoRequest,
        Protocol = NetworkOptions.ProtocolVersion,
    };

    /// <summary>Создаёт обновление состояния.</summary>
    /// <param name="state">Снимок.</param>
    /// <returns>Сообщение.</returns>
    public static NetworkMessage CreateStateUpdate(NetworkGameSnapshot state) => new()
    {
        Type = NetworkMessageTypes.StateUpdate,
        Protocol = NetworkOptions.ProtocolVersion,
        State = state,
    };

    /// <summary>Создаёт отказ на запрос гостя.</summary>
    /// <param name="error">Причина.</param>
    /// <returns>Сообщение.</returns>
    public static NetworkMessage CreateRequestRejected(string error) => new()
    {
        Type = NetworkMessageTypes.RequestRejected,
        Protocol = NetworkOptions.ProtocolVersion,
        Error = error,
    };

    /// <summary>Создаёт пинг.</summary>
    /// <returns>Сообщение.</returns>
    public static NetworkMessage CreatePing() => new() { Type = NetworkMessageTypes.Ping, Protocol = NetworkOptions.ProtocolVersion };

    /// <summary>Создаёт понг.</summary>
    /// <returns>Сообщение.</returns>
    public static NetworkMessage CreatePong() => new() { Type = NetworkMessageTypes.Pong, Protocol = NetworkOptions.ProtocolVersion };

    /// <summary>Создаёт сообщение о завершении соединения.</summary>
    /// <returns>Сообщение.</returns>
    public static NetworkMessage CreateBye() => new() { Type = NetworkMessageTypes.Bye, Protocol = NetworkOptions.ProtocolVersion };
}

/// <summary>Ход в сетевом сообщении: пункты, кубик и признаки вида хода.</summary>
public sealed class NetworkMove
{
    /// <summary>Номер исходного пункта (1..24), в том числе для выброса; 0 для ввода с бара и пропуска.</summary>
    public int From { get; set; }

    /// <summary>Номер целевого пункта (1..24) или 0 для выброса/пропуска.</summary>
    public int To { get; set; }

    /// <summary>Значение кубика 1..6 или 0 для пропуска.</summary>
    public int Die { get; set; }

    /// <summary>Ход вводит шашку с бара.</summary>
    public bool IsBarEntry { get; set; }

    /// <summary>Ход выбрасывает шашку.</summary>
    public bool IsBearOff { get; set; }

    /// <summary>Пропуск хода.</summary>
    public bool IsPass { get; set; }

    /// <summary>Шаг шашкой с головы (длинные нарды).</summary>
    public bool IsHeadStep { get; set; }

    /// <summary>Шаг с головы разрешает ещё один шаг с головы в этом ходе.</summary>
    public bool GrantsExtraHeadStep { get; set; }

    /// <summary>Преобразует ход Core в сетевой.</summary>
    /// <param name="move">Ход.</param>
    /// <returns>Сетевое представление.</returns>
    public static NetworkMove FromMove(Move move) => new()
    {
        // Выброс несёт исходный пункт: без него ToMove не восстановит Move.BearOff и ведущий ответит «Некорректный ход.».
        From = move.IsBarEntry || move.IsPass ? 0 : move.From.Number,
        To = move.IsBarEntry ? move.To.Number : move.IsBearOff || move.IsPass ? 0 : move.To.Number,
        Die = move.Die,
        IsBarEntry = move.IsBarEntry,
        IsBearOff = move.IsBearOff,
        IsPass = move.IsPass,
        IsHeadStep = move.IsHeadStep,
        GrantsExtraHeadStep = move.GrantsExtraHeadStep,
    };

    /// <summary>Преобразует сетевой ход в ход Core.</summary>
    /// <returns>Ход или <see cref="Move.None"/> при некорректных данных.</returns>
    public Move ToMove()
    {
        if (IsPass)
        {
            return Move.Pass();
        }

        if (IsBarEntry && To is >= 1 and <= 24 && Die is >= Dice.MinValue and <= Dice.MaxValue)
        {
            return Move.BarEntry(Point.FromNumber(To), Die);
        }

        if (IsBearOff && From is >= 1 and <= 24 && Die is >= Dice.MinValue and <= Dice.MaxValue)
        {
            return Move.BearOff(Point.FromNumber(From), Die);
        }

        if (!IsBearOff && !IsBarEntry && From is >= 1 and <= 24 && To is >= 1 and <= 24 && Die is >= Dice.MinValue and <= Dice.MaxValue)
        {
            var move = Move.Play(Point.FromNumber(From), Point.FromNumber(To), Die);
            return IsHeadStep ? move.AsHeadStep(GrantsExtraHeadStep) : move;
        }

        return Move.None;
    }
}

/// <summary>Сериализация доски и состояния партии для сети.</summary>
public sealed class NetworkBoard
{
    /// <summary>Число белых шашек на пунктах 1..24.</summary>
    public int[] White { get; set; } = Array.Empty<int>();

    /// <summary>Число чёрных шашек на пунктах 1..24.</summary>
    public int[] Black { get; set; } = Array.Empty<int>();

    /// <summary>Белые шашки на баре.</summary>
    public int BarWhite { get; set; }

    /// <summary>Чёрные шашки на баре.</summary>
    public int BarBlack { get; set; }

    /// <summary>Белые шашки в доме (выброшенные).</summary>
    public int HomeWhite { get; set; }

    /// <summary>Чёрные шашки в доме (выброшенные).</summary>
    public int HomeBlack { get; set; }
}

/// <summary>Кодирование доски и ходов без знания правил (правила остаются в Core).</summary>
public static class NetworkBoardCodec
{
    /// <summary>Кодирует доску.</summary>
    /// <param name="board">Позиция.</param>
    /// <returns>Сетевое представление.</returns>
    public static NetworkBoard Encode(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);
        var white = new int[Point.Count];
        var black = new int[Point.Count];
        for (var index = 0; index < Point.Count; index++)
        {
            var point = Point.FromIndex(index);
            white[index] = board.GetCheckers(point, PlayerColor.White);
            black[index] = board.GetCheckers(point, PlayerColor.Black);
        }

        return new NetworkBoard
        {
            White = white,
            Black = black,
            BarWhite = board.BarCount(PlayerColor.White),
            BarBlack = board.BarCount(PlayerColor.Black),
            HomeWhite = board.HomeCount(PlayerColor.White),
            HomeBlack = board.HomeCount(PlayerColor.Black),
        };
    }

    /// <summary>Декодирует доску; проверяет размеры массивов и неотрицательность счётчиков.</summary>
    /// <param name="data">Сетевое представление.</param>
    /// <returns>Доска или отказ.</returns>
    public static Result<Board> Decode(NetworkBoard? data)
    {
        if (data is null || data.White is null || data.Black is null || data.White.Length != Point.Count || data.Black.Length != Point.Count)
        {
            return Result<Board>.Fail("Некорректное описание доски.");
        }

        if (data.White.Any(count => count < 0) || data.Black.Any(count => count < 0)
            || data.BarWhite < 0 || data.BarBlack < 0 || data.HomeWhite < 0 || data.HomeBlack < 0)
        {
            return Result<Board>.Fail("Отрицательное число шашек в доске.");
        }

        var board = Board.CreateEmpty();
        for (var index = 0; index < Point.Count; index++)
        {
            var point = Point.FromIndex(index);
            if (data.White[index] > 0)
            {
                board = board.WithPoint(point, PlayerColor.White, data.White[index]);
            }

            if (data.Black[index] > 0)
            {
                board = board.WithPoint(point, PlayerColor.Black, data.Black[index]);
            }
        }

        if (data.BarWhite > 0)
        {
            board = board.WithBar(PlayerColor.White, data.BarWhite);
        }

        if (data.BarBlack > 0)
        {
            board = board.WithBar(PlayerColor.Black, data.BarBlack);
        }

        if (data.HomeWhite > 0)
        {
            board = board.WithHome(PlayerColor.White, data.HomeWhite);
        }

        if (data.HomeBlack > 0)
        {
            board = board.WithHome(PlayerColor.Black, data.HomeBlack);
        }

        return Result<Board>.Ok(board);
    }
}

/// <summary>Полный снимок партии, по которому гость восстанавливает своё состояние.</summary>
public sealed class NetworkGameSnapshot
{
    /// <summary>Имя варианта нард (short/long).</summary>
    public string Variant { get; set; } = NardyVariant.Short.Name;

    /// <summary>Игрок, чей сейчас ход.</summary>
    public string CurrentPlayer { get; set; } = PlayerColor.White.Name;

    /// <summary>Игрок, который делал ход в снимке (совпадает с CurrentPlayer, пока ход не завершён).</summary>
    public string? TurnActor { get; set; }

    /// <summary>
    /// Номер броска ведущего; гость запускает анимацию броска только при его смене, а не на каждый снимок хода.
    /// 0 у старого ведущего без поля — тогда гость определяет новый бросок по пустому списку шагов хода.
    /// </summary>
    public long RollId { get; set; }

    /// <summary>Текущая доска.</summary>
    public NetworkBoard Board { get; set; } = new();

    /// <summary>Доска на начало текущего хода (для восстановления оставшихся кубиков).</summary>
    public NetworkBoard TurnStartBoard { get; set; } = new();

    /// <summary>Кубики начала хода (First, Second) или пусто.</summary>
    public int[]? TurnStartDice { get; set; }

    /// <summary>Шаги, уже применённые в текущем ходе.</summary>
    public List<NetworkMove> TurnMoves { get; set; } = new();

    /// <summary>Ход сыгран и ждёт подтверждения «Закончить ход».</summary>
    public bool AwaitingEndTurn { get; set; }

    /// <summary>Журнал ходов для отображения.</summary>
    public List<string> MoveLog { get; set; } = new();

    /// <summary>Сделано ходов.</summary>
    public int MovesPlayed { get; set; }

    /// <summary>Сбито белых шашек.</summary>
    public int HitsWhite { get; set; }

    /// <summary>Сбито чёрных шашек.</summary>
    public int HitsBlack { get; set; }

    /// <summary>Пункты последнего хода для подсветки.</summary>
    public List<int> LastMovePoints { get; set; } = new();

    /// <summary>Цвет последнего хода (White/Black) или пусто.</summary>
    public string? LastMover { get; set; }

    /// <summary>Бросков белых.</summary>
    public int WhiteRolls { get; set; }

    /// <summary>Дублей белых.</summary>
    public int WhiteDoubles { get; set; }

    /// <summary>Очков на кубиках белых.</summary>
    public int WhitePips { get; set; }

    /// <summary>Бросков чёрных.</summary>
    public int BlackRolls { get; set; }

    /// <summary>Дублей чёрных.</summary>
    public int BlackDoubles { get; set; }

    /// <summary>Очков на кубиках чёрных.</summary>
    public int BlackPips { get; set; }

    /// <summary>Восстанавливает состояние партии по снимку.</summary>
    /// <param name="rules">Правила варианта из Core.</param>
    /// <returns>Восстановленное состояние или отказ.</returns>
    public Result<GameState> Restore(IRules rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        var actor = ParsePlayer(string.IsNullOrWhiteSpace(TurnActor) ? CurrentPlayer : TurnActor);
        if (actor.IsFailure)
        {
            return Result<GameState>.Fail(actor.Error);
        }

        var startBoard = NetworkBoardCodec.Decode(TurnStartBoard);
        if (startBoard.IsFailure)
        {
            return Result<GameState>.Fail(startBoard.Error);
        }

        var state = new GameState(rules, startBoard.Value, actor.Value);
        if (TurnStartDice is { Length: 2 } diceValues)
        {
            var dice = Dice.TryCreate(diceValues[0], diceValues[1]);
            if (dice.IsFailure)
            {
                return Result<GameState>.Fail(dice.Error);
            }

            var rolled = state.Roll(dice.Value);
            if (rolled.IsFailure)
            {
                return Result<GameState>.Fail(rolled.Error);
            }
        }
        else if (TurnStartDice is { Length: > 0 })
        {
            return Result<GameState>.Fail("Некорректные кубики в снимке состояния.");
        }

        foreach (var move in TurnMoves)
        {
            var applied = state.ApplyMove(move.ToMove());
            if (!applied.IsSuccess)
            {
                return Result<GameState>.Fail("Не удалось восстановить ход из снимка: " + applied.Error);
            }
        }

        var finalBoard = NetworkBoardCodec.Decode(Board);
        if (finalBoard.IsFailure)
        {
            return Result<GameState>.Fail(finalBoard.Error);
        }

        // Скрытые счётчики шагов с головы длинных нард восстанавливаются применением ходов,
        // поэтому сверяем видимую позицию (пункты, бар и дом), а не полное внутреннее состояние доски.
        if (!SamePosition(NetworkBoardCodec.Encode(state.Board), Board))
        {
            return Result<GameState>.Fail("Доска снимка не совпадает с восстановленными ходами.");
        }

        return Result<GameState>.Ok(state);
    }

    private static bool SamePosition(NetworkBoard first, NetworkBoard second) =>
        first.White.AsSpan().SequenceEqual(second.White)
        && first.Black.AsSpan().SequenceEqual(second.Black)
        && first.BarWhite == second.BarWhite
        && first.BarBlack == second.BarBlack
        && first.HomeWhite == second.HomeWhite
        && first.HomeBlack == second.HomeBlack;

    /// <summary>Разбирает имя цвета игрока.</summary>
    /// <param name="name">White/Black.</param>
    /// <returns>Цвет или отказ.</returns>
    public static Result<PlayerColor> ParsePlayer(string? name) =>
        name == PlayerColor.White.Name ? Result<PlayerColor>.Ok(PlayerColor.White)
        : name == PlayerColor.Black.Name ? Result<PlayerColor>.Ok(PlayerColor.Black)
        : Result<PlayerColor>.Fail("Неизвестный игрок в сетевом сообщении.");
}
