using System.Globalization;
using Nardy.App.Services;

namespace Nardy.App.ViewModels;

/// <summary>
/// Ход как у профи (спека 17, §3.3–3.5): автобросок, подсказка над доской, статистика кубиков и итог партии.
/// Правила хода по-прежнему проверяет только <see cref="GameState"/>.
/// </summary>
public sealed partial class MainViewModel
{
    private const string EndTurnHintText = "Ход сделан: «Закончить ход» или «Отмена хода»";
    private const string ChooseCheckerHintText = "Ваш ход: выберите шашку";
    private const string ChooseTargetHintText = "Выберите, куда пойти";
    private const string RollHintText = "Ваш ход: бросьте кубики";
    private const string NoMovesHintText = "Ходов нет: пропустите ход";
    private const string OpponentTurnHintText = "Ход соперника";
    private const string GameOverHintText = "Партия окончена";
    private const string VictoryTitle = "Победа";
    private const string DefeatTitle = "Поражение";

    private readonly DiceTally _humanDice = new();
    private readonly DiceTally _opponentDice = new();

    /// <summary>Бросать кубики автоматически в начале хода человека (по умолчанию включено, спека 17, §3.3).</summary>
    public bool AutoRoll
    {
        get => _autoRoll;
        set
        {
            if (SetProperty(ref _autoRoll, value))
            {
                SaveSettings();
            }
        }
    }

    /// <summary>Подсказка над доской: чей ход и что делать.</summary>
    public string TurnHintText
    {
        get
        {
            if (IsGameOver)
            {
                return GameOverHintText;
            }

            if (IsNetworkGame)
            {
                if (_networkDisconnected)
                {
                    return NetworkDisconnectedText;
                }

                if (_networkRequestPending)
                {
                    return NetworkMoveSentText;
                }

                if (_awaitingEndTurn && _turnActor == _human)
                {
                    return EndTurnHintText;
                }

                if (!IsHumanTurn)
                {
                    return NetworkOpponentTurnText;
                }

                if (_game.Dice is null)
                {
                    return RollHintText;
                }

                if (_game.GetLegalMoves().Count == 0)
                {
                    return NoMovesHintText;
                }

                return _selectedFrom is not null || _barSelected ? ChooseTargetHintText : ChooseCheckerHintText;
            }

            if (IsFriendGame)
            {
                return FriendHintText();
            }

            if (IsAiThinking)
            {
                return AiThinkingText;
            }

            if (_awaitingEndTurn)
            {
                return EndTurnHintText;
            }

            if (!IsHumanTurn)
            {
                return OpponentTurnHintText;
            }

            if (_game.Dice is null)
            {
                return RollHintText;
            }

            if (_game.GetLegalMoves().Count == 0)
            {
                return NoMovesHintText;
            }

            return _selectedFrom is not null || _barSelected ? ChooseTargetHintText : ChooseCheckerHintText;
        }
    }

    /// <summary>Подсказка относится к ходу человека: плашка рисуется акцентом.</summary>
    public bool IsTurnHintAccent => !IsGameOver && !IsAiThinking && (IsNetworkGame ? IsHumanTurn || (_awaitingEndTurn && _turnActor == _human) : IsFriendGame || IsHumanTurn || _awaitingEndTurn);

    /// <summary>Сколько бросков, дублей и очков выпало каждой стороне в партии (спека 17, §3.4).</summary>
    public string StatsDiceText => IsFriendGame
        ? string.Create(
            CultureInfo.CurrentCulture,
            $"Кубики — Белые: бросков {_humanDice.Rolls}, дублей {_humanDice.Doubles}, очков {_humanDice.Pips} · Чёрные: бросков {_opponentDice.Rolls}, дублей {_opponentDice.Doubles}, очков {_opponentDice.Pips}")
        : string.Create(
            CultureInfo.CurrentCulture,
            $"Кубики — вы: бросков {_humanDice.Rolls}, дублей {_humanDice.Doubles}, очков {_humanDice.Pips} · соперник: бросков {_opponentDice.Rolls}, дублей {_opponentDice.Doubles}, очков {_opponentDice.Pips}");

    /// <summary>Заголовок карточки итога: «Победа»/«Поражение» или «Победа белых»/«Победа чёрных»; пусто, пока партия идёт.</summary>
    public string ResultTitle
    {
        get
        {
            if (!IsGameOver)
            {
                return string.Empty;
            }

            if (IsFriendGame)
            {
                return _game.Winner is { } winner
                    ? $"Победа {(winner == PlayerColor.White ? "белых" : "чёрных")}"
                    : "Партия окончена";
            }

            return _game.Winner == _human ? VictoryTitle : DefeatTitle;
        }
    }

    /// <summary>Подробности карточки итога: ходы и сбитые шашки.</summary>
    public string ResultDetails => IsFriendGame
        ? string.Create(
            CultureInfo.CurrentCulture,
            $"Ходов сделано: {_movesPlayed} · сбито шашек: Белые {HitsBy(PlayerColor.White)}, Чёрные {HitsBy(PlayerColor.Black)}")
        : string.Create(
            CultureInfo.CurrentCulture,
            $"Ходов сделано: {_movesPlayed} · сбито шашек: вы {HitsBy(_human)}, соперник {HitsBy(_ai)}");

    private int HitsBy(PlayerColor color) => ReferenceEquals(color, PlayerColor.White) ? _hitsWhite : _hitsBlack;

    private void CountRoll(PlayerColor roller, Dice dice)
    {
        var tally = IsFriendGame
            ? (roller == PlayerColor.White ? _humanDice : _opponentDice)
            : (roller == _human ? _humanDice : _opponentDice);
        tally.Add(dice);
    }

    private void ResetDiceStats()
    {
        _humanDice.Reset();
        _opponentDice.Reset();
    }

    private void RefreshTurn()
    {
        OnPropertyChanged(nameof(TurnHintText));
        OnPropertyChanged(nameof(IsTurnHintAccent));
        OnPropertyChanged(nameof(StatsDiceText));
        OnPropertyChanged(nameof(ResultTitle));
        OnPropertyChanged(nameof(ResultDetails));
    }

    /// <summary>Счётчик бросков одной стороны.</summary>
    private sealed class DiceTally
    {
        public int Rolls { get; private set; }

        public int Doubles { get; private set; }

        public int Pips { get; private set; }

        public void Add(Dice dice)
        {
            Rolls++;
            if (dice.IsDouble)
            {
                Doubles++;
            }

            Pips += dice.Values().Sum();
        }

        public void Reset()
        {
            Rolls = 0;
            Doubles = 0;
            Pips = 0;
        }

        public void Set(int rolls, int doubles, int pips)
        {
            Rolls = rolls;
            Doubles = doubles;
            Pips = pips;
        }
    }
}
