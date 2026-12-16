namespace Nardy.Tests;

public sealed class AiFactoryTests
{
    private static IMoveSelector Create(DifficultyLevel level, IPositionEvaluator? evaluator = null) =>
        AiFactory.Create(level, evaluator, new Random(1));

    [Fact]
    public void Уровень_30_кю_играет_случайным_селектором()
    {
        Assert.IsType<RandomMoveSelector>(Create(DifficultyLevel.Novice));
    }

    [Fact]
    public void Уровень_25_кю_играет_смешанным_селектором()
    {
        Assert.IsType<MixedMoveSelector>(Create(DifficultyLevel.Learner));
    }

    [Fact]
    public void Уровень_20_кю_играет_смешанным_селектором()
    {
        Assert.IsType<MixedMoveSelector>(Create(DifficultyLevel.Beginner));
    }

    [Fact]
    public void Уровень_15_кю_играет_MCTS()
    {
        Assert.IsType<MctsMoveSelector>(Create(DifficultyLevel.Improver));
    }

    [Fact]
    public void Уровень_10_кю_играет_MCTS()
    {
        Assert.IsType<MctsMoveSelector>(Create(DifficultyLevel.Intermediate));
    }

    [Fact]
    public void Уровень_с_нейросетью_без_сети_бросает_DomainException()
    {
        Assert.Throws<DomainException>(() => Create(DifficultyLevel.Advanced));
    }

    [Fact]
    public void Мастер_без_сети_бросает_DomainException()
    {
        Assert.Throws<DomainException>(() => Create(DifficultyLevel.Master));
    }

    [Fact]
    public void Сообщение_об_отсутствии_сети_называет_ранг_уровня()
    {
        var error = Assert.Throws<DomainException>(() => Create(DifficultyLevel.Advanced));
        Assert.Contains("5 кю", error.Message);
    }

    [Fact]
    public void Нейросетевой_уровень_с_готовой_сетью_играет_нейро_MCTS()
    {
        Assert.IsType<NeuralMctsMoveSelector>(Create(DifficultyLevel.Advanced, new HeuristicEvaluator()));
    }

    [Fact]
    public void Уровень_9_кю_с_готовой_сетью_играет_нейро_MCTS()
    {
        Assert.IsType<NeuralMctsMoveSelector>(Create(DifficultyLevel.Apprentice, new HeuristicEvaluator()));
    }

    [Fact]
    public void Мастер_с_готовой_сетью_играет_нейро_MCTS()
    {
        Assert.IsType<NeuralMctsMoveSelector>(Create(DifficultyLevel.Master, new HeuristicEvaluator()));
    }

    [Fact]
    public void Уровень_9_кю_без_сети_бросает_DomainException()
    {
        Assert.Throws<DomainException>(() => Create(DifficultyLevel.Apprentice));
    }

    [Fact]
    public void Нейросетевой_уровень_с_неготовой_сетью_бросает_DomainException()
    {
        var notReady = new StubEvaluator((_, _) => 0.5f, isReady: false);
        Assert.Throws<DomainException>(() => Create(DifficultyLevel.Expert, notReady));
    }

    [Fact]
    public void Уровень_без_сети_игнорирует_неготовый_оценщик()
    {
        var notReady = new StubEvaluator((_, _) => 0.5f, isReady: false);
        Assert.IsType<MctsMoveSelector>(Create(DifficultyLevel.Intermediate, notReady));
    }

    [Fact]
    public void Фабрика_без_источника_случайности_запрещена()
    {
        Assert.Throws<ArgumentNullException>(() => AiFactory.Create(DifficultyLevel.Novice, null, null!));
    }

    [Fact]
    public void Фабрика_без_уровня_запрещена()
    {
        Assert.Throws<ArgumentNullException>(() => AiFactory.Create(null!, null, new Random(1)));
    }
}
