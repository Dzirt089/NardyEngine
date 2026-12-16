namespace Nardy.Core;

/// <summary>
/// Уровень сложности ИИ от Novice (30 кю) до Master (5 дан). Реализация ИИ — отдельный слой; здесь только описание уровней.
/// </summary>
public sealed class DifficultyLevel : Enumeration
{
    /// <summary>Порог нейросети: ранги 9 кю и сильнее играют только с сетью, 10 кю и слабее — без неё (AGENTS_NARDY.md §4).</summary>
    private const int WeakestNeuralKyu = 9;

    /// <summary>Наибольшая доля случайных ходов: 100 % — ход выбирается наугад.</summary>
    public const int MaxRandomnessPercent = 100;

    /// <summary>Новичок, 30 кю: всегда случайный легальный ход.</summary>
    public static readonly DifficultyLevel Novice = new(1, "Novice", 30, 0, MaxRandomnessPercent, 0);

    /// <summary>Ученик, 25 кю: 60 % случайных ходов, остальные — эвристика.</summary>
    public static readonly DifficultyLevel Learner = new(7, "Learner", 25, 0, 60, 0);

    /// <summary>Начинающий, 20 кю: 15 % случайных ходов, остальные — эвристика.</summary>
    public static readonly DifficultyLevel Beginner = new(2, "Beginner", 20, 0, 15, 0);

    /// <summary>Продвинутый ученик, 15 кю: MCTS с небольшим бюджетом playout-ов.</summary>
    public static readonly DifficultyLevel Improver = new(8, "Improver", 15, 200, 0, 0);

    /// <summary>Средний, 10 кю: MCTS с увеличенным бюджетом playout-ов.</summary>
    public static readonly DifficultyLevel Intermediate = new(3, "Intermediate", 10, 800, 0, 0);

    /// <summary>Подмастерье, 9 кю: нужна нейросеть; оценка позиции после своего хода (1 ply).</summary>
    public static readonly DifficultyLevel Apprentice = new(9, "Apprentice", 9, 75, 0, 1);

    /// <summary>Сильный любитель, 5 кю: нужна нейросеть; 1 ply.</summary>
    public static readonly DifficultyLevel Advanced = new(4, "Advanced", 5, 100, 0, 1);

    /// <summary>Эксперт, 1 дан: нужна нейросеть; 2 ply.</summary>
    public static readonly DifficultyLevel Expert = new(5, "Expert", 0, 150, 0, 2);

    /// <summary>Мастер, 5 дан: нужна нейросеть; 3 ply.</summary>
    public static readonly DifficultyLevel Master = new(6, "Master", -4, 200, 0, 3);

    private DifficultyLevel(int id, string name, int rankKyu, int playoutBudget, int randomnessPercent, int searchDepth)
        : base(id, name)
    {
        RankKyu = rankKyu;
        PlayoutBudget = playoutBudget;
        RandomnessPercent = randomnessPercent;
        SearchDepth = searchDepth;
        NeuralNetworkRequired = rankKyu <= WeakestNeuralKyu;
    }

    /// <summary>
    /// Ранг в шкале кю: положительное число — кю, ноль и отрицательные — дан (1 дан = 0, 5 дан = −4).
    /// Единая числовая шкала позволяет сравнивать уровни обычным сравнением чисел.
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
    /// 2 и 3 — с учётом ответов; 0 — уровень не ищет сетью.
    /// </summary>
    public int SearchDepth { get; }

    /// <summary>Читаемое название ранга, например «30 кю» или «5 дан».</summary>
    public string RankLabel => RankKyu > 0 ? $"{RankKyu} кю" : $"{1 - RankKyu} дан";
}
