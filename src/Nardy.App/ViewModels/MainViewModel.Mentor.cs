using System.Globalization;
using Nardy.App.Services;

namespace Nardy.App.ViewModels;

/// <summary>Наставник: подсказка лучшего хода, оценка сыгранного хода и журнал промахов (спека 18).</summary>
public sealed partial class MainViewModel
{
    private const string HintPrefix = "Подсказка:";
    private const string ReviewPrefix = "Оценка хода:";
    private const string BetterPrefix = "Лучше:";
    private const string UndoneText = "Ход отменён.";

    private readonly List<string> _mistakeLog = new();
    private IReadOnlyList<Move> _hintMoves = Array.Empty<Move>();
    private DelegateCommand? _hintCommand;
    private bool _hintPending;
    private string? _reviewText;
    private int _mistakes;
    private int _inaccuracies;
    private int _hintsUsed;
    private int _reviewedTurns;
    private Task _mentorWork = Task.CompletedTask;
    private Task<TurnReview?> _pendingReview = NoReview;

    private static Task<TurnReview?> NoReview { get; } = Task.FromResult<TurnReview?>(null);

    /// <summary>Показать лучший вариант оставшейся части хода.</summary>
    public DelegateCommand HintCommand => _hintCommand ??= new DelegateCommand(_ => ShowHint(), _ => CanHint);

    /// <summary>Подсказка доступна: кубики брошены, есть ходы, ход не закончен и подсказка не считается.</summary>
    public bool CanHint =>
        !IsNetworkGame && _selector is not null && IsHumanTurn && !IsAiThinking && !IsGameOver && !_awaitingEndTurn && !_hintPending
        && _game.Dice is not null && _game.GetLegalMoves().Any(move => !move.IsPass);

    /// <summary>Оценка последнего законченного хода человека или пустая строка.</summary>
    public string ReviewText => _reviewText ?? string.Empty;

    /// <summary>Неточности и ошибки партии по порядку.</summary>
    public IReadOnlyList<string> MistakeLog => _mistakeLog.AsReadOnly();

    /// <summary>В партии были промахи.</summary>
    public bool HasMistakes => _mistakeLog.Count > 0;

    /// <summary>Счётчик наставника за партию.</summary>
    public string MentorSummaryText => string.Create(
        CultureInfo.CurrentCulture,
        $"Наставник — ошибок {_mistakes}, неточностей {_inaccuracies}, подсказок {_hintsUsed}");

    /// <summary>Строка панели действий: оценка хода и события, без повтора подсказки над доской (спека 18, §3).</summary>
    public string ActionNoteText
    {
        get
        {
            var status = WithoutTurnHint(StatusText);
            if (_reviewText is null)
            {
                return status;
            }

            return status.Length == 0 ? _reviewText : $"{_reviewText} {status}";
        }
    }

    /// <summary>Строку панели действий стоит показывать.</summary>
    public bool HasActionNote => !HasPrimaryAction && ActionNoteText.Length > 0;

    /// <summary>Считает лучший вариант оставшейся части хода вне UI-потока и рисует его стрелками.</summary>
    public void ShowHint()
    {
        if (!CanHint)
        {
            return;
        }

        _hintPending = true;
        _hintsUsed++;
        var version = _gameVersion;
        var rules = _game.Rules;
        var board = _game.Board;
        var player = _human;
        var dice = _game.RemainingDice.ToArray();
        var evaluator = MentorEvaluator.For(SelectedVariant.Variant, _evaluators);
        RefreshMentor();

        _mentorWork = Task.Run(() =>
        {
            IReadOnlyList<Move> moves = Array.Empty<Move>();
            try
            {
                moves = MoveMentor.BestTurn(MoveMentor.EnumerateTurns(rules, board, player, dice, evaluator))?.Moves ?? moves;
            }
            catch (Exception ex)
            {
                MainViewModelLog.MentorFailed(_logger, ex);
            }

            _dispatcher.Post(() => ApplyHint(version, board, moves));
        });
    }

    private void ApplyHint(int version, Board board, IReadOnlyList<Move> moves)
    {
        if (version != _gameVersion)
        {
            return;
        }

        _hintPending = false;
        if (board.Equals(_game.Board) && IsHumanTurn && moves.Count > 0)
        {
            _hintMoves = moves;
            StatusText = $"{HintPrefix} {FormatMoves(moves)}.";
        }

        Refresh();
    }

    /// <summary>Разбирает законченный ход человека вне UI-потока; результат опубликует ход соперника (спека 18, §2.5).</summary>
    /// <param name="start">Начало хода.</param>
    private void ReviewTurn(TurnStart start)
    {
        var version = _gameVersion;
        var rules = _game.Rules;
        var played = _game.Board;
        var player = _human;
        var dice = start.Dice.Values();
        var evaluator = MentorEvaluator.For(SelectedVariant.Variant, _evaluators);
        var prior = _mentorWork;
        _pendingReview = Task.Run(async () =>
        {
            // Подсказка могла ещё считаться: оценщик не вызывается из двух потоков сразу.
            await prior.ConfigureAwait(false);
            try
            {
                return MoveMentor.Review(rules, start.Board, player, dice, played, evaluator);
            }
            catch (Exception ex)
            {
                MainViewModelLog.MentorFailed(_logger, ex);
                return null;
            }
        });
        _mentorWork = _pendingReview;
    }

    private Task<TurnReview?> TakePendingReview()
    {
        var pending = _pendingReview;
        _pendingReview = NoReview;
        return pending;
    }

    private void ApplyReview(int version, TurnReview review)
    {
        if (version != _gameVersion)
        {
            return;
        }

        _reviewedTurns++;
        var grade = review.Grade;
        var better = FormatMoves(review.Best.Moves);
        _reviewText = grade.IsMistake
            ? $"{ReviewPrefix} {grade.Title}. {BetterPrefix} {better}."
            : $"{ReviewPrefix} {grade.Title}.";
        if (grade == MoveGrade.Mistake)
        {
            _mistakes++;
        }
        else if (grade == MoveGrade.Inaccuracy)
        {
            _inaccuracies++;
        }

        if (grade.IsMistake)
        {
            _mistakeLog.Add(string.Create(CultureInfo.CurrentCulture, $"Ход {_reviewedTurns}: {grade.Title.ToLower(CultureInfo.CurrentCulture)}, лучше {better}"));
        }

        RefreshMentor();
    }

    private void ResetMentor()
    {
        _mistakeLog.Clear();
        _hintMoves = Array.Empty<Move>();
        _hintPending = false;
        _reviewText = null;
        _mistakes = 0;
        _inaccuracies = 0;
        _hintsUsed = 0;
        _reviewedTurns = 0;
        _pendingReview = NoReview;
    }

    private void ClearHint() => _hintMoves = Array.Empty<Move>();

    private IReadOnlyList<HintArrow> BuildHintArrows() =>
        HintArrow.Chain(_hintMoves.Where(move => !move.IsPass).Select(HintArrow.From).ToList());

    private void RefreshMentor()
    {
        OnPropertyChanged(nameof(CanHint));
        OnPropertyChanged(nameof(ReviewText));
        OnPropertyChanged(nameof(MistakeLog));
        OnPropertyChanged(nameof(HasMistakes));
        OnPropertyChanged(nameof(MentorSummaryText));
        OnPropertyChanged(nameof(ActionNoteText));
        OnPropertyChanged(nameof(HasActionNote));
        HintCommand.RaiseCanExecuteChanged();
    }

    private static string FormatMoves(IReadOnlyList<Move> moves) => string.Join(", ", moves);

    private static string WithoutTurnHint(string status)
    {
        // Эти фразы уже показывает пилюля над доской (TurnHintText).
        var text = status
            .Replace("Ход отменён: выберите шашку.", UndoneText, StringComparison.Ordinal)
            .Replace("Выберите шашку.", string.Empty, StringComparison.Ordinal)
            .Replace(EndTurnHintText + ".", string.Empty, StringComparison.Ordinal)
            .Replace(AiThinkingText, string.Empty, StringComparison.Ordinal);
        return text.Trim();
    }
}
