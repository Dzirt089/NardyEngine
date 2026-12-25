namespace Nardy.App.ViewModels;

/// <summary>Локальная партия с другом (hot-seat): общий ход двух людей на одном устройстве без ИИ (спека 24).</summary>
public sealed partial class MainViewModel
{
    private const string FriendRollSuffix = ": бросьте кубики.";

    /// <summary>Цвет, чей сейчас ход в партии с другом: в ожидании подтверждения — цвет сделавшего ход.</summary>
    private PlayerColor ActiveFriendColor => _awaitingEndTurn ? _turnActor : _game.CurrentPlayer;

    /// <summary>Начинает (или продолжает) ход следующего игрока в партии с другом.</summary>
    private void StartFriendTurn()
    {
        _turnActor = _game.CurrentPlayer;
        _awaitingEndTurn = false;
        ClearSelection();
        _turnStart = null;
        _turnSteps.Clear();
        if (_autoRoll)
        {
            Roll();
            return;
        }

        StatusText = FriendRollStatus(_turnActor);
        Refresh();
    }

    private string FriendRollStatus(PlayerColor color) => $"Ходят {ColorTitles[color].ToLowerInvariant()}{FriendRollSuffix}";

    private string FriendHintText()
    {
        if (_awaitingEndTurn)
        {
            return EndTurnHintText;
        }

        var color = ColorTitles[_game.CurrentPlayer].ToLowerInvariant();
        if (_game.Dice is null)
        {
            return $"Ходят {color}{FriendRollSuffix.TrimEnd('.')}";
        }

        if (_game.GetLegalMoves().Count == 0)
        {
            return $"Ходят {color}: ходов нет — пропустите ход";
        }

        return _selectedFrom is not null || _barSelected
            ? $"Ходят {color}: выберите, куда пойти"
            : $"Ходят {color}: выберите шашку";
    }

    private string FriendOpeningSummary(Dice dice, PlayerColor first) =>
        $"Розыгрыш первого хода: у Белых {dice.First}, у Чёрных {dice.Second} — первыми ходят {ColorTitles[first].ToLowerInvariant()}.";
}
