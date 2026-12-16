namespace Nardy.Core;

/// <summary>
/// Общая основа генераторов легальных ходов: перебор в глубину по значениям кубиков с отбором последовательностей
/// максимальной длины и правилом большего кубика. Одиночные шаги даёт наследник.
/// </summary>
public abstract class StepSearchMoveGenerator : IMoveGenerator
{
    /// <summary>Допустимые одиночные шаги на один кубик в позиции.</summary>
    /// <param name="board">Позиция.</param>
    /// <param name="player">Игрок.</param>
    /// <param name="die">Значение кубика.</param>
    /// <param name="remainingDice">Все ещё не сыгранные кубики, включая <paramref name="die"/>.</param>
    /// <returns>Шаги.</returns>
    protected abstract IReadOnlyList<Move> GetSteps(Board board, PlayerColor player, int die, IReadOnlyList<int> remainingDice);

    /// <inheritdoc />
    public IReadOnlyList<IReadOnlyList<Move>> GenerateSequences(Board board, PlayerColor player, Dice dice)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(player);

        var sequences = Generate(board, player, dice.Values());
        return sequences
            .Select(sequence => (IReadOnlyList<Move>)Array.AsReadOnly(sequence))
            .ToList()
            .AsReadOnly();
    }

    /// <inheritdoc />
    public IReadOnlyList<Move> GenerateLegalMoves(Board board, PlayerColor player, IReadOnlyList<int> remainingDice)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(remainingDice);

        // Полный перебор последовательностей слишком дорог для MCTS (миллионы вызовов), поэтому здесь считается
        // только наибольшая глубина с запоминанием позиций; результат совпадает с первыми ходами GenerateSequences.
        var sorted = remainingDice.OrderBy(die => die).ToList();
        var cache = new Dictionary<(Board Board, long Dice), int>();
        var longest = MaxDepth(board, player, sorted, cache);
        if (longest == 0)
        {
            return Array.AsReadOnly(Array.Empty<Move>());
        }

        var candidates = new List<Move>();
        var tried = new HashSet<int>();
        for (var i = 0; i < remainingDice.Count; i++)
        {
            var die = remainingDice[i];
            if (!tried.Add(die))
            {
                continue;
            }

            var rest = RemoveOne(sorted, die);
            foreach (var step in GetSteps(board, player, die, remainingDice))
            {
                if (1 + MaxDepth(board.ApplyMove(step, player), player, rest, cache) == longest && !candidates.Contains(step))
                {
                    candidates.Add(step);
                }
            }
        }

        var twoDifferentDice = remainingDice.Count == 2 && remainingDice[0] != remainingDice[1];
        if (longest == 1 && twoDifferentDice)
        {
            var larger = Math.Max(remainingDice[0], remainingDice[1]);
            var withLarger = candidates.Where(move => move.Die == larger).ToList();
            if (withLarger.Count > 0)
            {
                candidates = withLarger;
            }
        }

        return candidates.AsReadOnly();
    }

    /// <summary>Наибольшее число кубиков, которое можно сыграть из позиции; результаты запоминаются по (доска, кубики).</summary>
    private int MaxDepth(Board board, PlayerColor player, List<int> sortedDice, Dictionary<(Board Board, long Dice), int> cache)
    {
        if (sortedDice.Count == 0)
        {
            return 0;
        }

        var key = (board, EncodeDice(sortedDice));
        if (cache.TryGetValue(key, out var known))
        {
            return known;
        }

        var best = 0;
        for (var i = 0; i < sortedDice.Count && best < sortedDice.Count; i++)
        {
            // Список отсортирован: одинаковые значения идут подряд и дают одинаковые ветви.
            if (i > 0 && sortedDice[i] == sortedDice[i - 1])
            {
                continue;
            }

            var rest = RemoveOne(sortedDice, sortedDice[i]);
            foreach (var step in GetSteps(board, player, sortedDice[i], sortedDice))
            {
                best = Math.Max(best, 1 + MaxDepth(board.ApplyMove(step, player), player, rest, cache));
                if (best == sortedDice.Count)
                {
                    break;
                }
            }
        }

        cache[key] = best;
        return best;
    }

    private static List<int> RemoveOne(List<int> sortedDice, int die)
    {
        var rest = new List<int>(sortedDice);
        rest.Remove(die);
        return rest;
    }

    private static long EncodeDice(List<int> sortedDice)
    {
        const int Base = Dice.MaxValue + 1;
        long key = 0;
        foreach (var die in sortedDice)
        {
            key = (key * Base) + die;
        }

        return key;
    }

    private List<Move[]> Generate(Board board, PlayerColor player, IReadOnlyList<int> dice)
    {
        var found = new List<Move[]>();
        Search(board, player, dice.ToList(), new List<Move>(), found);

        var longest = found.Count == 0 ? 0 : found.Max(sequence => sequence.Length);
        if (longest == 0)
        {
            return [];
        }

        var maximal = found.Where(sequence => sequence.Length == longest).ToList();

        // Правило большего кубика: два разных кубика, сыграть можно только один — обязателен больший, если им есть чем ходить.
        var twoDifferentDice = dice.Count == 2 && dice[0] != dice[1];
        if (longest == 1 && twoDifferentDice)
        {
            var larger = Math.Max(dice[0], dice[1]);
            var withLarger = maximal.Where(sequence => sequence[0].Die == larger).ToList();
            if (withLarger.Count > 0)
            {
                maximal = withLarger;
            }
        }

        return Deduplicate(maximal);
    }

    private void Search(Board board, PlayerColor player, List<int> remaining, List<Move> current, List<Move[]> found)
    {
        var extended = false;
        var triedDice = new HashSet<int>();

        for (var i = 0; i < remaining.Count; i++)
        {
            var die = remaining[i];

            // Одинаковые значения (дубль) дают одинаковые ветви — повторять их незачем.
            if (!triedDice.Add(die))
            {
                continue;
            }

            foreach (var step in GetSteps(board, player, die, remaining))
            {
                extended = true;
                var next = new List<int>(remaining);
                next.RemoveAt(i);
                current.Add(step);
                Search(board.ApplyMove(step, player), player, next, current, found);
                current.RemoveAt(current.Count - 1);
            }
        }

        if (!extended)
        {
            found.Add(current.ToArray());
        }
    }

    private static List<Move[]> Deduplicate(List<Move[]> sequences)
    {
        var result = new List<Move[]>();
        foreach (var sequence in sequences)
        {
            if (!result.Any(existing => existing.AsSpan().SequenceEqual(sequence)))
            {
                result.Add(sequence);
            }
        }

        return result;
    }
}
