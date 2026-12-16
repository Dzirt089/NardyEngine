namespace Nardy.Core;

/// <summary>
/// Состояние партии: доска, правила, чей ход, кубики и статус. Все ожидаемые отказы возвращаются как
/// <see cref="Result{T}"/> или <see cref="MoveResult"/>, исключения — только при нарушении инварианта.
/// </summary>
public sealed class GameState
{
    private readonly List<int> _remainingDice = [];

    /// <summary>Начинает партию с стартовой расстановки.</summary>
    /// <param name="rules">Правила варианта (D-001).</param>
    /// <param name="firstPlayer">Игрок, который ходит первым.</param>
    public GameState(IRules rules, PlayerColor firstPlayer)
        : this(rules, CreateStart(rules), firstPlayer)
    {
    }

    /// <summary>Создаёт партию из произвольной позиции (тесты, задачи, продолжение партии).</summary>
    /// <param name="rules">Правила варианта.</param>
    /// <param name="board">Позиция.</param>
    /// <param name="currentPlayer">Чей ход.</param>
    public GameState(IRules rules, Board board, PlayerColor currentPlayer)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(currentPlayer);

        Rules = rules;
        Board = board;
        CurrentPlayer = currentPlayer;
        Status = GameStatus.InProgress;
    }

    /// <summary>Правила партии.</summary>
    public IRules Rules { get; }

    /// <summary>Текущая позиция.</summary>
    public Board Board { get; private set; }

    /// <summary>Игрок, чей сейчас ход.</summary>
    public PlayerColor CurrentPlayer { get; private set; }

    /// <summary>Выпавшие кубики текущей очереди или <see langword="null"/>, если бросок ещё не сделан.</summary>
    public Dice? Dice { get; private set; }

    /// <summary>Ещё не использованные значения кубиков.</summary>
    public IReadOnlyList<int> RemainingDice => _remainingDice.AsReadOnly();

    /// <summary>Статус партии.</summary>
    public GameStatus Status { get; private set; }

    /// <summary>Победитель завершённой партии, иначе <see langword="null"/>.</summary>
    public PlayerColor? Winner { get; private set; }

    /// <summary>Бросает кубики текущему игроку.</summary>
    /// <param name="random">Источник случайности (в тестах — с фиксированным seed).</param>
    /// <returns>Выпавший бросок или причина отказа.</returns>
    public Result<Dice> Roll(Random random)
    {
        ArgumentNullException.ThrowIfNull(random);
        var guard = CheckCanRoll();
        return guard.IsFailure ? Result<Dice>.Fail(guard.Error) : SetDice(Core.Dice.Roll(random));
    }

    /// <summary>Устанавливает заданный бросок (воспроизведение партии, тесты, задачи).</summary>
    /// <param name="dice">Бросок.</param>
    /// <returns>Принятый бросок или причина отказа.</returns>
    public Result<Dice> Roll(Dice dice)
    {
        var guard = CheckCanRoll();
        if (guard.IsFailure)
        {
            return Result<Dice>.Fail(guard.Error);
        }

        return dice.IsValid
            ? SetDice(dice)
            : Result<Dice>.Fail($"Значения кубиков должны быть от {Core.Dice.MinValue} до {Core.Dice.MaxValue}.");
    }

    /// <summary>Допустимые сейчас ходы; пусто, если кубики не брошены, партия окончена или ходить нечем (нужен пропуск).</summary>
    /// <returns>Неизменяемый список ходов.</returns>
    public IReadOnlyList<Move> GetLegalMoves()
    {
        if (Status.IsFinished || Dice is null)
        {
            return Array.AsReadOnly(Array.Empty<Move>());
        }

        return Rules.MoveGenerator.GenerateLegalMoves(Board, CurrentPlayer, _remainingDice);
    }

    /// <summary>Применяет ход текущего игрока или пропуск.</summary>
    /// <param name="move">Ход. <see cref="Move.Pass"/> принимается только если легальных ходов нет.</param>
    /// <returns>Итог с подробностями или причиной отказа; исключений на ожидаемых отказах нет.</returns>
    public MoveResult ApplyMove(Move move)
    {
        if (Status.IsFinished)
        {
            return MoveResult.Failure(move, "Партия уже завершена.");
        }

        if (Dice is null)
        {
            return MoveResult.Failure(move, "Сначала нужно бросить кубики.");
        }

        var legal = GetLegalMoves();

        if (move.IsPass)
        {
            if (legal.Count > 0)
            {
                return MoveResult.Failure(move, "Пропустить ход нельзя: есть легальные ходы.");
            }

            Board = Board.ApplyMove(move, CurrentPlayer);
            EndTurn();
            return MoveResult.Success(move, false, true);
        }

        if (move.IsNone)
        {
            return MoveResult.Failure(move, "Ход не задан.");
        }

        var legalIndex = legal.ToList().IndexOf(move);
        if (legalIndex < 0)
        {
            return MoveResult.Failure(move, ExplainIllegal(move));
        }

        // Применяется ход из списка легальных: только он несёт служебные признаки правил (например, шаг с головы).
        move = legal[legalIndex];

        var captured = !move.IsBearOff && Board.GetCheckers(move.To, CurrentPlayer.Opponent()) == 1;
        Board = Board.ApplyMove(move, CurrentPlayer);
        _remainingDice.Remove(move.Die);

        if (Rules.HasWon(Board, CurrentPlayer))
        {
            Status = GameStatus.FinishedByWin;
            Winner = CurrentPlayer;
            ClearDice();
            return MoveResult.Success(move, captured, true);
        }

        var turnCompleted = _remainingDice.Count == 0 || GetLegalMoves().Count == 0;
        if (turnCompleted)
        {
            EndTurn();
        }

        return MoveResult.Success(move, captured, turnCompleted);
    }

    /// <summary>Сдача партии.</summary>
    /// <param name="loser">Сдающийся игрок.</param>
    /// <returns>Успех или причина отказа.</returns>
    public Result<Unit> Resign(PlayerColor loser)
    {
        ArgumentNullException.ThrowIfNull(loser);
        if (Status.IsFinished)
        {
            return Result<Unit>.Fail("Партия уже завершена.");
        }

        Status = GameStatus.FinishedByResign;
        Winner = loser.Opponent();
        ClearDice();
        return Result<Unit>.Ok(Unit.Value);
    }

    private static Board CreateStart(IRules rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        return rules.CreateInitialBoard();
    }

    private Result CheckCanRoll()
    {
        if (Status.IsFinished)
        {
            return Result.Fail("Партия уже завершена.");
        }

        return Dice is not null
            ? Result.Fail("Кубики уже брошены: сначала сыграйте ходы или пропустите ход.")
            : Result.Ok();
    }

    private Result<Dice> SetDice(Dice dice)
    {
        Dice = dice;
        _remainingDice.Clear();
        _remainingDice.AddRange(dice.Values());
        return Result<Dice>.Ok(dice);
    }

    private string ExplainIllegal(Move move)
    {
        var reason = Rules.ValidateStep(Board, CurrentPlayer, move);
        if (reason.IsFailure)
        {
            return reason.Error;
        }

        if (!_remainingDice.Contains(move.Die))
        {
            return $"Кубик {move.Die} не выпал или уже использован.";
        }

        return "Ход допустим сам по себе, но нужно использовать максимально возможное число кубиков (при невозможности — больший).";
    }

    private void EndTurn()
    {
        ClearDice();
        CurrentPlayer = CurrentPlayer.Opponent();
    }

    private void ClearDice()
    {
        Dice = null;
        _remainingDice.Clear();
    }
}
