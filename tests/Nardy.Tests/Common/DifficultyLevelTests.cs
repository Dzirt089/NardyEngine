namespace Nardy.Tests;

public sealed class DifficultyLevelTests
{
    [Fact]
    public void Новичок_это_30_кю()
    {
        Assert.Equal("30 кю", DifficultyLevel.Novice.RankLabel);
    }

    [Fact]
    public void Мастер_это_5_дан()
    {
        Assert.Equal("5 дан", DifficultyLevel.Master.RankLabel);
    }

    [Fact]
    public void Эксперт_это_1_дан()
    {
        Assert.Equal("1 дан", DifficultyLevel.Expert.RankLabel);
    }

    [Fact]
    public void Новичок_играет_без_нейросети()
    {
        Assert.False(DifficultyLevel.Novice.NeuralNetworkRequired);
    }

    [Fact]
    public void Уровень_10_кю_играет_без_нейросети()
    {
        Assert.False(DifficultyLevel.Intermediate.NeuralNetworkRequired);
    }

    [Fact]
    public void Уровень_5_кю_требует_нейросеть()
    {
        Assert.True(DifficultyLevel.Advanced.NeuralNetworkRequired);
    }

    [Fact]
    public void Мастер_требует_нейросеть()
    {
        Assert.True(DifficultyLevel.Master.NeuralNetworkRequired);
    }

    [Fact]
    public void Бюджет_playout_растёт_вместе_с_силой_уровня()
    {
        Assert.True(DifficultyLevel.Master.PlayoutBudget > DifficultyLevel.Novice.PlayoutBudget);
    }

    [Fact]
    public void Все_девять_уровней_перечислены()
    {
        Assert.Equal(9, Enumeration.GetAll<DifficultyLevel>().Count);
    }

    [Fact]
    public void Новичок_играет_только_случайные_ходы()
    {
        Assert.Equal(100, DifficultyLevel.Novice.RandomnessPercent);
    }

    [Fact]
    public void Уровень_25_кю_играет_60_процентов_случайных_ходов()
    {
        Assert.Equal(60, DifficultyLevel.Learner.RandomnessPercent);
    }

    [Fact]
    public void Уровень_20_кю_играет_15_процентов_случайных_ходов()
    {
        Assert.Equal(15, DifficultyLevel.Beginner.RandomnessPercent);
    }

    [Fact]
    public void Уровень_15_кю_играет_MCTS_с_бюджетом()
    {
        Assert.True(DifficultyLevel.Improver.PlayoutBudget > 0);
    }

    [Fact]
    public void Уровень_15_кю_после_калибровки_имеет_бюджет_400()
    {
        Assert.Equal(400, DifficultyLevel.Improver.PlayoutBudget);
    }

    [Fact]
    public void Уровень_20_кю_не_использует_MCTS()
    {
        Assert.Equal(0, DifficultyLevel.Beginner.PlayoutBudget);
    }

    [Fact]
    public void Уровень_15_кю_играет_без_нейросети()
    {
        Assert.False(DifficultyLevel.Improver.NeuralNetworkRequired);
    }

    [Fact]
    public void Идентификаторы_уровней_уникальны()
    {
        var ids = Enumeration.GetAll<DifficultyLevel>().Select(level => level.Id).Distinct().Count();
        Assert.Equal(9, ids);
    }

    [Fact]
    public void Уровень_9_кю_требует_нейросеть()
    {
        Assert.True(DifficultyLevel.Apprentice.NeuralNetworkRequired);
    }

    [Fact]
    public void Уровень_9_кю_называется_9_кю()
    {
        Assert.Equal("9 кю", DifficultyLevel.Apprentice.RankLabel);
    }

    [Fact]
    public void Уровень_9_кю_ищет_на_один_ход()
    {
        Assert.Equal(1, DifficultyLevel.Apprentice.SearchDepth);
    }

    [Fact]
    public void Уровень_9_кю_играет_75_симуляций()
    {
        Assert.Equal(75, DifficultyLevel.Apprentice.PlayoutBudget);
    }

    [Fact]
    public void Мастер_ищет_на_два_хода()
    {
        Assert.Equal(2, DifficultyLevel.Master.SearchDepth);
    }

    [Fact]
    public void Эксперт_ищет_на_один_ход()
    {
        Assert.Equal(1, DifficultyLevel.Expert.SearchDepth);
    }

    [Fact]
    public void Ширина_нейропоиска_9_кю_равна_одному_кандидату()
    {
        Assert.Equal(1, DifficultyLevel.Apprentice.SearchWidth);
    }

    [Fact]
    public void Ширина_нейропоиска_5_кю_равна_двум_кандидатам()
    {
        Assert.Equal(2, DifficultyLevel.Advanced.SearchWidth);
    }

    [Fact]
    public void Эксперт_и_мастер_рассматривают_все_первые_ходы()
    {
        var widths = new[] { DifficultyLevel.Expert.SearchWidth, DifficultyLevel.Master.SearchWidth };
        Assert.Equal(new[] { 0, 0 }, widths);
    }

    [Fact]
    public void Нейросетевые_уровни_имеют_положительный_бюджет_и_глубину()
    {
        var levels = Enumeration.GetAll<DifficultyLevel>().Where(level => level.NeuralNetworkRequired).ToArray();
        Assert.All(levels, level =>
        {
            Assert.True(level.PlayoutBudget > 0);
            Assert.True(level.SearchDepth > 0);
        });
    }

    [Fact]
    public void Уровни_без_сети_не_задают_ширину_нейропоиска()
    {
        var invalid = Enumeration.GetAll<DifficultyLevel>()
            .Count(level => !level.NeuralNetworkRequired && level.SearchWidth != 0);
        Assert.Equal(0, invalid);
    }

    [Fact]
    public void Уровни_без_нейросети_не_ищут_сетью()
    {
        Assert.Equal(0, DifficultyLevel.Intermediate.SearchDepth);
    }

    [Fact]
    public void Глубина_поиска_с_сетью_не_убывает_с_силой_уровня()
    {
        Assert.True(DifficultyLevel.Master.SearchDepth >= DifficultyLevel.Apprentice.SearchDepth);
    }

    [Fact]
    public void Бюджет_нейросетевых_уровней_растёт_с_силой()
    {
        Assert.True(DifficultyLevel.Master.PlayoutBudget > DifficultyLevel.Apprentice.PlayoutBudget);
    }

    [Fact]
    public void У_каждого_нейросетевого_уровня_есть_глубина_и_бюджет()
    {
        var invalid = Enumeration.GetAll<DifficultyLevel>()
            .Count(level => level.NeuralNetworkRequired && (level.SearchDepth < 1 || level.PlayoutBudget < 1));
        Assert.Equal(0, invalid);
    }

    [Fact]
    public void Подпись_уровня_содержит_разряд_и_описание_через_слэш()
    {
        Assert.Equal("III разряд / Начинающий", DifficultyLevel.Beginner.DisplayLabel);
    }

    [Fact]
    public void Новичок_без_разряда()
    {
        Assert.Equal("Без разряда / Новичок", DifficultyLevel.Novice.DisplayLabel);
    }

    [Fact]
    public void Все_уровни_имеют_разряд_и_описание()
    {
        var invalid = Enumeration.GetAll<DifficultyLevel>()
            .Count(level => string.IsNullOrWhiteSpace(level.SportsRank)
                || string.IsNullOrWhiteSpace(level.Title)
                || !level.DisplayLabel.Contains(" / "));

        Assert.Equal(0, invalid);
    }

    [Fact]
    public void Нейроуровни_относятся_к_разряду_КМС()
    {
        var wrong = Enumeration.GetAll<DifficultyLevel>()
            .Count(level => level.NeuralNetworkRequired && level.SportsRank != "КМС");

        Assert.Equal(0, wrong);
    }

    [Fact]
    public void Разряды_по_силе_идут_от_без_разряда_до_КМС()
    {
        var ranks = Enumeration.GetAll<DifficultyLevel>()
            .OrderByDescending(level => level.RankKyu)
            .Select(level => level.SportsRank)
            .ToArray();

        Assert.Equal(
            new[] { "Без разряда", "Без разряда", "III разряд", "II разряд", "I разряд", "КМС", "КМС", "КМС", "КМС" },
            ranks);
    }

    [Fact]
    public void Механика_нейро_уровня_называет_глубину_и_оценки()
    {
        Assert.Equal("нейро-MCTS: глубина 1, 250 оценок сети на ход.", DifficultyLevel.Expert.MechanismText);
    }

    [Fact]
    public void Механика_MCTS_называет_бюджет()
    {
        Assert.Equal("MCTS: 800 симуляций на ход.", DifficultyLevel.Intermediate.MechanismText);
    }

    [Fact]
    public void Механика_новичка_говорит_о_случайных_ходах()
    {
        Assert.Equal("Случайные ходы: ход выбирается наугад.", DifficultyLevel.Novice.MechanismText);
    }
}
