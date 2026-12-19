namespace Nardy.App.ViewModels;

/// <summary>
/// Розыгрыш первого хода (D-023, правила вида спорта «Нарды», ст. 26.3): каждый бросает одну кость, при равенстве
/// бросок повторяется; больше — ходит первым и играет первым ходом оба выпавших числа. Правила хода проверяет
/// <see cref="GameState"/>: модель лишь выбирает, кто начинает, и передаёт ему эти кубики.
/// </summary>
public sealed partial class MainViewModel
{
    private const string OpeningPendingText = "Первый ход разыгрывается: каждый бросает по кости.";
    private const string OpeningPrefix = "Розыгрыш первого хода";

    /// <summary>Разыгрывать первый ход кубиками (по умолчанию включено); выключено — партию начинают Белые.</summary>
    public bool OpeningRoll
    {
        get => _openingRoll;
        set
        {
            if (SetProperty(ref _openingRoll, value))
            {
                SaveSettings();
            }
        }
    }

    /// <summary>
    /// Кости розыгрыша текущей партии: <see cref="Dice.First"/> — кость Белых, <see cref="Dice.Second"/> — Чёрных;
    /// <see langword="null"/>, пока розыгрыша не было или он выключен.
    /// </summary>
    public Dice? OpeningDice => _openingDice;

    private void PlayOpening()
    {
        _openingPending = false;
        Dice dice;
        do
        {
            // Две независимые кости одного честного ГСЧ — то же, что каждый бросает свою (D-022).
            dice = Dice.Roll(_diceRandom);
        }
        while (dice.IsDouble);

        _openingDice = dice;
        var first = dice.First > dice.Second ? PlayerColor.White : PlayerColor.Black;
        _game = new GameState(_game.Rules, _game.Board, first);
        if (IsFriendGame)
        {
            _turnActor = first;
            var friendSummary = FriendOpeningSummary(dice, first);
            var friendRolled = _game.Roll(dice);
            if (friendRolled.IsFailure)
            {
                StatusText = friendRolled.Error;
                Refresh();
                return;
            }

            BeginHumanTurn(dice);
            StatusText = $"{friendSummary} {StatusText}";
            return;
        }

        var summary = OpeningSummary(dice, first);
        if (first == _ai)
        {
            // Итог розыгрыша ставится до запуска ИИ: ответ ИИ может прийти раньше, чем вернётся StartAiTurn.
            _openingNote = summary;
            StartAiTurn(dice, summary);
            return;
        }

        var rolled = _game.Roll(dice);
        if (rolled.IsFailure)
        {
            StatusText = rolled.Error;
            Refresh();
            return;
        }

        BeginHumanTurn(dice);
        StatusText = $"{summary} {StatusText}";
    }

    /// <summary>Итог розыгрыша для строки после первого хода соперника: показывается один раз, затем забывается.</summary>
    private string TakeOpeningNote()
    {
        var note = _openingNote is null ? string.Empty : _openingNote + " ";
        _openingNote = null;
        return note;
    }

    private string OpeningSummary(Dice dice, PlayerColor first)
    {
        var humanDie = _human == PlayerColor.White ? dice.First : dice.Second;
        var opponentDie = _human == PlayerColor.White ? dice.Second : dice.First;
        var starter = first == _human ? "начинаете вы" : "начинает соперник";
        return $"{OpeningPrefix}: у вас {humanDie}, у соперника {opponentDie} — {starter}.";
    }
}
