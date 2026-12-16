namespace Nardy.Tests;

/// <summary>D-007: для длинных нард нет нейросетевой модели, нейросетевые уровни без оценщика бросают DomainException.</summary>
public sealed class LongAiFactoryTests
{
    private static IMoveSelector Create(NardyVariant variant, DifficultyLevel level, IPositionEvaluator? evaluator = null) =>
        AiFactory.Create(variant, level, evaluator, new Random(1));

    [Fact]
    public void Длинные_нарды_30_кю_играют_случайным_селектором()
    {
        Assert.IsType<RandomMoveSelector>(Create(NardyVariant.Long, DifficultyLevel.Novice));
    }

    [Fact]
    public void Длинные_нарды_20_кю_играют_смешанным_селектором()
    {
        Assert.IsType<MixedMoveSelector>(Create(NardyVariant.Long, DifficultyLevel.Beginner));
    }

    [Fact]
    public void Длинные_нарды_15_кю_играют_MCTS_длинных_нард()
    {
        Assert.IsType<LongMctsMoveSelector>(Create(NardyVariant.Long, DifficultyLevel.Improver));
    }

    [Fact]
    public void Длинные_нарды_10_кю_играют_MCTS_длинных_нард()
    {
        Assert.IsType<LongMctsMoveSelector>(Create(NardyVariant.Long, DifficultyLevel.Intermediate));
    }

    [Fact]
    public void Короткие_нарды_через_вариант_играют_прежним_MCTS()
    {
        Assert.IsType<MctsMoveSelector>(Create(NardyVariant.Short, DifficultyLevel.Improver));
    }

    [Theory]
    [InlineData(9)]
    [InlineData(5)]
    public void Нейросетевой_уровень_длинных_нард_без_модели_бросает_DomainException(int kyu)
    {
        var level = kyu == 9 ? DifficultyLevel.Apprentice : DifficultyLevel.Advanced;
        Assert.Throws<DomainException>(() => Create(NardyVariant.Long, level));
    }

    [Fact]
    public void Пять_дан_длинных_нард_без_модели_бросает_DomainException()
    {
        Assert.Throws<DomainException>(() => Create(NardyVariant.Long, DifficultyLevel.Master));
    }

    [Fact]
    public void Нейросетевой_уровень_длинных_нард_с_неготовой_моделью_бросает_DomainException()
    {
        var notReady = new StubEvaluator((_, _) => 0.5f, isReady: false);
        Assert.Throws<DomainException>(() => Create(NardyVariant.Long, DifficultyLevel.Expert, notReady));
    }

    [Fact]
    public void Сообщение_об_отсутствии_модели_называет_вариант()
    {
        var error = Assert.Throws<DomainException>(() => Create(NardyVariant.Long, DifficultyLevel.Advanced));
        Assert.Contains("Long", error.Message);
    }

    [Fact]
    public void Нейросетевой_уровень_длинных_нард_с_готовой_моделью_играет_нейро_MCTS()
    {
        Assert.IsType<NeuralMctsMoveSelector>(Create(NardyVariant.Long, DifficultyLevel.Advanced, new LongHeuristicEvaluator()));
    }

    [Fact]
    public void Фабрика_по_правилам_длинных_нард_выбирает_MCTS_длинных_нард()
    {
        var selector = AiFactory.Create(DifficultyLevel.Improver, null, new Random(1), new LongRules());
        Assert.IsType<LongMctsMoveSelector>(selector);
    }

    [Fact]
    public void Фабрика_без_варианта_запрещена()
    {
        Assert.Throws<ArgumentNullException>(() => AiFactory.Create(null!, DifficultyLevel.Novice, null, new Random(1)));
    }
}
