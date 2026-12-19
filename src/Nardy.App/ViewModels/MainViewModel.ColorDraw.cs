using System.Globalization;

namespace Nardy.App.ViewModels;

/// <summary>Этап розыгрыша цвета: соперник бросает кость, затем человек, затем объявляется победитель.</summary>
public enum ColorDrawStage
{
    /// <summary>Розыгрыш не идёт.</summary>
    Hidden,

    /// <summary>Соперник бросает кость.</summary>
    OpponentRoll,

    /// <summary>Человек бросает кость.</summary>
    HumanRoll,

    /// <summary>Обе кости на столе, объявлен победитель розыгрыша.</summary>
    Result,
}

/// <summary>
/// Розыгрыш цвета в начале партии с ИИ: каждый бросает одну кость, больше — играет Белыми и ходит первыми;
/// при равенстве бросок повторяется. Победитель первым ходом играет оба выпавших числа (D-023).
/// </summary>
public sealed partial class MainViewModel
{
    private const string ColorDrawTitleText = "Розыгрыш цвета";
    private const string ColorDrawOpponentRollText = "Соперник бросает кубик…";
    private const string ColorDrawHumanRollFormat = "Соперник выбросил {0}. Ваш бросок…";
    private const string ColorDrawYouStartText = "первыми ходите вы — белые.";
    private const string ColorDrawOpponentStartsText = "первыми ходит соперник — белые, вы играете чёрными.";

    private const string ColorDrawNextText = "Дальше";
    private const string ColorDrawStartText = "Начать игру";

    private bool _colorDrawOpen;
    private ColorDrawStage _colorDrawStage = ColorDrawStage.Hidden;
    private int _colorDrawHumanDie;
    private int _colorDrawOpponentDie;
    private DelegateCommand? _advanceColorDrawCommand;

    /// <summary>Команда «Дальше» в баннере розыгрыша цвета.</summary>
    public DelegateCommand AdvanceColorDrawCommand => _advanceColorDrawCommand ??= new DelegateCommand(_ => AdvanceColorDraw());

    /// <summary>Соперник сейчас бросает кость (для анимации баннера).</summary>
    public bool IsColorDrawOpponentRolling => _colorDrawOpen && _colorDrawStage == ColorDrawStage.OpponentRoll;

    /// <summary>Человек сейчас бросает кость (для анимации баннера).</summary>
    public bool IsColorDrawHumanRolling => _colorDrawOpen && _colorDrawStage == ColorDrawStage.HumanRoll;

    /// <summary>Текст кнопки баннера: «Дальше» на этапах броска, «Начать игру» после объявления победителя.</summary>
    public string ColorDrawActionText => _colorDrawStage == ColorDrawStage.Result ? ColorDrawStartText : ColorDrawNextText;

    /// <summary>Идёт розыгрыш цвета: до его окончания ходы недоступны.</summary>
    public bool IsColorDrawOpen => _colorDrawOpen;

    /// <summary>Текущий этап розыгрыша цвета.</summary>
    public ColorDrawStage ColorDrawStage => _colorDrawStage;

    /// <summary>Заголовок баннера розыгрыша цвета.</summary>
    public string ColorDrawTitle => ColorDrawTitleText;

    /// <summary>Кость человека в розыгрыше; 0, пока розыгрыш не начат.</summary>
    public int ColorDrawHumanDie => _colorDrawHumanDie;

    /// <summary>Кость соперника в розыгрыше; 0, пока розыгрыш не начат.</summary>
    public int ColorDrawOpponentDie => _colorDrawOpponentDie;

    /// <summary>Кость соперника уже видима (после его броска).</summary>
    public bool ColorDrawOpponentVisible => _colorDrawStage is ColorDrawStage.HumanRoll or ColorDrawStage.Result;

    /// <summary>Кость человека уже видима (после его броска).</summary>
    public bool ColorDrawHumanVisible => _colorDrawStage == ColorDrawStage.Result;

    /// <summary>Кость соперника текстом для баннера или прочерк, пока она не брошена.</summary>
    public string ColorDrawOpponentDieText => ColorDrawOpponentVisible
        ? _colorDrawOpponentDie.ToString(CultureInfo.InvariantCulture)
        : "—";

    /// <summary>Кость человека текстом для баннера или прочерк, пока она не брошена.</summary>
    public string ColorDrawHumanDieText => ColorDrawHumanVisible
        ? _colorDrawHumanDie.ToString(CultureInfo.InvariantCulture)
        : "—";

    /// <summary>Пояснение текущего этапа розыгрыша цвета.</summary>
    public string ColorDrawText => _colorDrawStage switch
    {
        ColorDrawStage.OpponentRoll => ColorDrawOpponentRollText,
        ColorDrawStage.HumanRoll => string.Format(CultureInfo.CurrentCulture, ColorDrawHumanRollFormat, _colorDrawOpponentDie),
        ColorDrawStage.Result => ColorDrawResultText(),
        _ => string.Empty,
    };

    /// <summary>Принудительный цвет человека для тестов; <see langword="null"/> — цвет определяется жребием.</summary>
    internal PlayerColor? ForcedHumanColorForTests { get; set; }

    /// <summary>Продвигает розыгрыш цвета: бросок соперника → бросок человека → итог → начало партии.</summary>
    public void AdvanceColorDraw()
    {
        if (!_colorDrawOpen)
        {
            return;
        }

        switch (_colorDrawStage)
        {
            case ColorDrawStage.OpponentRoll:
                _colorDrawStage = ColorDrawStage.HumanRoll;
                RaiseColorDrawChanged();
                break;
            case ColorDrawStage.HumanRoll:
                _colorDrawStage = ColorDrawStage.Result;
                StatusText = ColorDrawResultText();
                RaiseColorDrawChanged();
                Refresh();
                break;
            case ColorDrawStage.Result:
                CompleteColorDraw();
                break;
        }
    }

    private void BeginColorDraw()
    {
        Dice dice;
        do
        {
            dice = Dice.Roll(_diceRandom);
        }
        while (dice.IsDouble);

        var humanDie = dice.First;
        var opponentDie = dice.Second;
        if (ForcedHumanColorForTests is { } forced)
        {
            var humanStarts = forced == PlayerColor.White;
            if (humanDie > opponentDie != humanStarts)
            {
                (humanDie, opponentDie) = (opponentDie, humanDie);
            }
        }

        _colorDrawHumanDie = humanDie;
        _colorDrawOpponentDie = opponentDie;
        _openingDice = Dice.Of(Math.Max(humanDie, opponentDie), Math.Min(humanDie, opponentDie));
        _human = humanDie > opponentDie ? PlayerColor.White : PlayerColor.Black;
        _ai = _human.Opponent();
        _turnActor = PlayerColor.White;
        _openingPending = false;
        _colorDrawStage = ColorDrawStage.OpponentRoll;
        _colorDrawOpen = true;
        StatusText = ColorDrawTitleText;
    }

    private void ResetColorDraw()
    {
        _colorDrawOpen = false;
        _colorDrawStage = ColorDrawStage.Hidden;
        _colorDrawHumanDie = 0;
        _colorDrawOpponentDie = 0;
    }

    private void CompleteColorDraw()
    {
        if (_openingDice is not { } dice)
        {
            ResetColorDraw();
            RaiseColorDrawChanged();
            return;
        }

        var summary = ColorDrawResultText();
        var humanStarts = _colorDrawHumanDie > _colorDrawOpponentDie;
        _colorDrawOpen = false;
        _colorDrawStage = ColorDrawStage.Hidden;

        if (humanStarts)
        {
            var rolled = _game.Roll(dice);
            if (rolled.IsFailure)
            {
                StatusText = rolled.Error;
                RaiseColorDrawChanged();
                Refresh();
                return;
            }

            BeginHumanTurn(dice);
            StatusText = $"{summary} {StatusText}";
            RaiseColorDrawChanged();
            Refresh();
            return;
        }

        RaiseColorDrawChanged();
        StartAiTurn(dice, summary);
    }

    private string ColorDrawResultText()
    {
        var humanStarts = _colorDrawHumanDie > _colorDrawOpponentDie;
        return string.Create(
            CultureInfo.CurrentCulture,
            $"Розыгрыш цвета: у вас {_colorDrawHumanDie}, у соперника {_colorDrawOpponentDie} — {(humanStarts ? ColorDrawYouStartText : ColorDrawOpponentStartsText)}");
    }

    private void RaiseColorDrawChanged()
    {
        OnPropertyChanged(nameof(IsColorDrawOpen));
        OnPropertyChanged(nameof(ColorDrawStage));
        OnPropertyChanged(nameof(ColorDrawHumanDie));
        OnPropertyChanged(nameof(ColorDrawOpponentDie));
        OnPropertyChanged(nameof(ColorDrawOpponentVisible));
        OnPropertyChanged(nameof(ColorDrawHumanVisible));
        OnPropertyChanged(nameof(ColorDrawOpponentDieText));
        OnPropertyChanged(nameof(ColorDrawHumanDieText));
        OnPropertyChanged(nameof(ColorDrawText));
        OnPropertyChanged(nameof(IsColorDrawOpponentRolling));
        OnPropertyChanged(nameof(IsColorDrawHumanRolling));
        OnPropertyChanged(nameof(ColorDrawActionText));
    }
}
