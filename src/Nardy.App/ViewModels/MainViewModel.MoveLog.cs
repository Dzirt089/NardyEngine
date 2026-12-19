using System.Collections.ObjectModel;
using System.Globalization;

namespace Nardy.App.ViewModels;

/// <summary>Журнал ходов партии для боковой панели широкого экрана (спека 21, §2).</summary>
public sealed partial class MainViewModel
{
    // ObservableCollection — стабильный экземпляр: ItemsControl слушает INotifyCollectionChanged. Новый экземпляр на каждое
    // изменение (AsReadOnly) роняет Avalonia в ItemCollection.SetSource (проверено на окне Desktop 19.12.2026).
    private readonly ObservableCollection<string> _moveLog = new();
    private readonly List<string> _pendingHumanMoves = new();

    /// <summary>Строки журнала ходов: «1. Белые: 13/7 (6), 8/3 (5)»; одна строка на ход стороны.</summary>
    public IReadOnlyList<string> MoveLog => _moveLog;

    /// <summary>В журнале есть хотя бы одна запись.</summary>
    public bool HasMoveLog => _moveLog.Count > 0;

    private void RecordHumanStep(Move move) => _pendingHumanMoves.Add(move.ToString());

    /// <summary>Записывает набранные шаги человека одной строкой журнала.</summary>
    private void AppendHumanMoveLog()
    {
        if (_pendingHumanMoves.Count == 0)
        {
            return;
        }

        _moveLog.Add(FormatMoveLogEntry(IsFriendGame || IsNetworkGame ? _turnActor : _human, _pendingHumanMoves));
        _pendingHumanMoves.Clear();
        OnPropertyChanged(nameof(HasMoveLog));
    }

    private void AppendAiMoveLog(IReadOnlyList<string> moves)
    {
        if (moves.Count == 0)
        {
            return;
        }

        _moveLog.Add(FormatMoveLogEntry(_ai, moves));
        OnPropertyChanged(nameof(HasMoveLog));
    }

    private void ResetMoveLog()
    {
        _moveLog.Clear();
        _pendingHumanMoves.Clear();
        OnPropertyChanged(nameof(HasMoveLog));
    }

    private string FormatMoveLogEntry(PlayerColor color, IReadOnlyList<string> moves) =>
        string.Create(CultureInfo.CurrentCulture, $"{_moveLog.Count + 1}. {ColorTitles[color]}: {string.Join(", ", moves)}");
}
