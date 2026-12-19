namespace Nardy.Core;

/// <summary>
/// Уровень сложности ИИ от Novice (30 кю) до Master (5 дан). Реализация ИИ — отдельный слой; здесь только описание уровней.
/// Кю/дан — внутренняя нотация (RankLabel); в интерфейсе показывается разряд ЕВСК как ориентир сложности и описательное
/// название (DisplayLabel «разряд / описание»), а также механика уровня (MechanismText). Разряд — ориентир по шкале ЕВСК,
/// не официальное спортивное звание: программа разряда не присваивает (D-019).
/// </summary>
public sealed class DifficultyLevel : Enumeration
{
    /// <summary>Порог нейросети: ранги 9 кю и сильнее играют только с сетью, 10 кю и слабее — без неё (AGENTS_NARDY.md §4).</summary>
    private const int WeakestNeuralKyu = 9;

    /// <summary>Наибольшая доля случайных ходов: 100 % — ход выбирается наугад.</summary>
    public const int MaxRandomnessPercent = 100;

    /// <summary>Разряд-ориентир для уровней без подтверждённой силы: разряда слабее III в ЕВСК нет.</summary>
    public const string NoRank = "Без разряда";

    /// <summary>Разряд-ориентир для нейросетевых уровней: их сила различается недостоверно (К-2..К-4 отчёта калибровки).</summary>
    public const string CandidateMasterRank = "КМС";

    /// <summary>Новичок, 30 кю: всегда случайный легальный ход.</summary>
    public static readonly DifficultyLevel Novice = new(1, "Novice", 30, 0, MaxRandomnessPercent, 0, 0, NoRank, "Новичок");

    /// <summary>Ученик, 25 кю: 60 % случайных ходов, остальные — эвристика.</summary>
    public static readonly DifficultyLevel Learner = new(7, "Learner", 25, 0, 60, 0, 0, NoRank, "Ученик");

    /// <summary>Начинающий, 20 кю: 15 % случайных ходов, остальные — эвристика.</summary>
    public static readonly DifficultyLevel Beginner = new(2, "Beginner", 20, 0, 15, 0, 0, "III разряд", "Начинающий");

    /// <summary>Продвинутый ученик, 15 кю: MCTS с небольшим бюджетом playout-ов.</summary>
    public static readonly DifficultyLevel Improver = new(8, "Improver", 15, 400, 0, 0, 0, "II разряд", "Продвинутый");

    /// <summary>Средний, 10 кю: MCTS с увеличенным бюджетом playout-ов.</summary>
    public static readonly DifficultyLevel Intermediate = new(3, "Intermediate", 10, 800, 0, 0, 0, "I разряд", "Любитель");

    /// <summary>Подмастерье, 9 кю: нужна нейросеть; оценка позиции после своего хода с шириной 1 (жадный шаг).</summary>
    public static readonly DifficultyLevel Apprentice = new(9, "Apprentice", 9, 75, 0, 1, 1, CandidateMasterRank, "Сильный любитель");

    /// <summary>Сильный любитель, 5 кю: нужна нейросеть; свой ход с шириной 2.</summary>
    public static readonly DifficultyLevel Advanced = new(4, "Advanced", 5, 150, 0, 1, 2, CandidateMasterRank, "Эксперт");

    /// <summary>Эксперт, 1 дан: нужна нейросеть; полный перебор своего хода (глубина 1).</summary>
    public static readonly DifficultyLevel Expert = new(5, "Expert", 0, 250, 0, 1, 0, CandidateMasterRank, "Мастер");

    /// <summary>Мастер, 5 дан: нужна нейросеть; свой ход и ответ соперника (глубина 2).</summary>
    public static readonly DifficultyLevel Master = new(6, "Master", -4, 800, 0, 2, 0, CandidateMasterRank, "Гроссмейстер");

    private DifficultyLevel(
        int id,
        string name,
        int rankKyu,
        int playoutBudget,
        int randomnessPercent,
        int searchDepth,
        int searchWidth,
        string sportsRank,
        string title)
        : base(id, name)
    {
        RankKyu = rankKyu;
        PlayoutBudget = playoutBudget;
        RandomnessPercent = randomnessPercent;
        SearchDepth = searchDepth;
        SearchWidth = searchWidth;
        SportsRank = sportsRank;
        Title = title;
        NeuralNetworkRequired = rankKyu <= WeakestNeuralKyu;
    }

    /// <summary>
    /// Ранг в шкале кю: положительное число — кю, ноль и отрицательные — дан (1 дан = 0, 5 дан = −4).
    /// Единая числовая шкала позволяет сравнивать уровни обычным сравнением чисел. Внутренняя нотация, в списке не выводится.
    /// </summary>
    public int RankKyu { get; }

    /// <summary>Требуется ли нейросетевая оценка позиции (иначе уровень играет без сети).</summary>
    public bool NeuralNetworkRequired { get; }

    /// <summary>Бюджет симуляций MCTS на ход (playout-ов или оценок сетью); 0 — уровень не использует MCTS.</summary>
    public int PlayoutBudget { get; }

    /// <summary>Доля случайных ходов в процентах (0..100): чем слабее уровень, тем она выше.</summary>
    public int RandomnessPercent { get; }

    /// <summary>
    /// Глубина поиска с нейросетью в ходах сторон: 1 — оценка позиции после собственного хода,
    /// 2 и больше — с учётом ответов; 0 — уровень не ищет сетью.
    /// </summary>
    public int SearchDepth { get; }

    /// <summary>
    /// Ширина отбора первых шагов для нейропоиска: сколько кандидатов (по быстрой оценке после шага)
    /// доигрывается полно; 0 — рассматриваются все легальные шаги. Для уровней без сети не используется.
    /// </summary>
    public int SearchWidth { get; }

    /// <summary>Разряд ЕВСК как ориентир сложности: «Без разряда», «III разряд», «II разряд», «I разряд» или «КМС».</summary>
    public string SportsRank { get; }

    /// <summary>Описательное название уровня для интерфейса: «Новичок», «Любитель», «Сильный любитель», «Гроссмейстер» и т. п.</summary>
    public string Title { get; }

    /// <summary>Подпись для списка уровней: «разряд / описание», например «III разряд / Начинающий».</summary>
    public string DisplayLabel => $"{SportsRank} / {Title}";

    /// <summary>
    /// Описание механики уровня для интерфейса: чем именно играет соперник (случайные ходы, эвристика, MCTS,
    /// нейро-MCTS с глубиной и числом оценок сети).
    /// </summary>
    public string MechanismText
    {
        get
        {
            if (NeuralNetworkRequired)
            {
                return $"нейро-MCTS: глубина {SearchDepth}, {PlayoutBudget} оценок сети на ход.";
            }

            if (RandomnessPercent >= MaxRandomnessPercent)
            {
                return "Случайные ходы: ход выбирается наугад.";
            }

            if (PlayoutBudget > 0)
            {
                return $"MCTS: {PlayoutBudget} симуляций на ход.";
            }

            return $"Эвристика + {RandomnessPercent} % случайных ходов.";
        }
    }

    /// <summary>Внутренняя нотация ранга, например «30 кю» или «5 дан»; в списке уровней показывается <see cref="DisplayLabel"/>.</summary>
    public string RankLabel => RankKyu > 0 ? $"{RankKyu} кю" : $"{1 - RankKyu} дан";
}
