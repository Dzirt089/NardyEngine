using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Nardy.Bench;

/// <summary>Бар обоих цветов в JSON позиции.</summary>
public sealed record BoardBar(int White, int Black);

/// <summary>Дом обоих цветов в JSON позиции.</summary>
public sealed record BoardHome(int White, int Black);

/// <summary>Доска в JSON: 24 пункта (положительное — белые, отрицательное — чёрные), бар и дом.</summary>
public sealed record BoardState(int[] Points, BoardBar Bar, BoardHome Home);

/// <summary>Фиксированная тестовая позиция: id, стадия, игрок, кубики и доска.</summary>
public sealed record Position(string Id, string Stage, string Player, int[] Dice, BoardState Board);

/// <summary>Файл набора позиций.</summary>
public sealed record PositionFile(string Rules, Position[] Positions);

/// <summary>Оценка отдельного легального первого шага.</summary>
public sealed record MoveEquity(string Move, double Equity);

/// <summary>Эталон для позиции: лучший шаг и оценки всех первых шагов.</summary>
public sealed record ExpectedPosition(string Id, string BestMove, double BestEquity, int LegalMovesCount, MoveEquity[] LegalMoves);

/// <summary>Файл эталонных оценок.</summary>
public sealed record ExpectedFile(string Evaluator, ExpectedPosition[] Positions);

/// <summary>Преобразования между доской и JSON, ключи ходов.</summary>
public static class BoardCodec
{
    /// <summary>Международные короткие нарды (D-010, как в приложении и матчах).</summary>
    public static readonly ShortRules ShortInternational = new(closedPointBlocksPassage: false);

    /// <summary>Настройки JSON: camelCase, отступы, русский текст без экранирования.</summary>
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>Доска → JSON-состояние.</summary>
    public static BoardState ToState(Board board)
    {
        var points = new int[24];
        for (var i = 0; i < 24; i++)
        {
            var point = Point.FromNumber(i + 1);
            points[i] = board.GetCheckers(point, PlayerColor.White) - board.GetCheckers(point, PlayerColor.Black);
        }

        return new BoardState(
            points,
            new BoardBar(board.BarCount(PlayerColor.White), board.BarCount(PlayerColor.Black)),
            new BoardHome(board.HomeCount(PlayerColor.White), board.HomeCount(PlayerColor.Black)));
    }

    /// <summary>JSON-состояние → доска.</summary>
    public static Board FromState(BoardState state)
    {
        var board = Board.CreateEmpty();
        for (var i = 0; i < Math.Min(24, state.Points.Length); i++)
        {
            var value = state.Points[i];
            var point = Point.FromNumber(i + 1);
            if (value > 0)
            {
                board = board.WithPoint(point, PlayerColor.White, value);
            }
            else if (value < 0)
            {
                board = board.WithPoint(point, PlayerColor.Black, -value);
            }
        }

        if (state.Bar.White > 0)
        {
            board = board.WithBar(PlayerColor.White, state.Bar.White);
        }

        if (state.Bar.Black > 0)
        {
            board = board.WithBar(PlayerColor.Black, state.Bar.Black);
        }

        if (state.Home.White > 0)
        {
            board = board.WithHome(PlayerColor.White, state.Home.White);
        }

        if (state.Home.Black > 0)
        {
            board = board.WithHome(PlayerColor.Black, state.Home.Black);
        }

        return board;
    }

    /// <summary>Имя игрока из JSON ("White"/"Black").</summary>
    public static PlayerColor ParsePlayer(string name) =>
        string.Equals(name, "White", StringComparison.OrdinalIgnoreCase)
            ? PlayerColor.White
            : string.Equals(name, "Black", StringComparison.OrdinalIgnoreCase)
                ? PlayerColor.Black
                : throw new ArgumentException($"Неизвестный игрок: {name}.");

    /// <summary>Канонический ключ хода для сопоставления отчётов.</summary>
    public static string MoveKey(Move move)
    {
        if (move.IsPass)
        {
            return "pass";
        }

        if (move.IsNone)
        {
            return "none";
        }

        if (move.IsBarEntry)
        {
            return $"bar/{move.To.Number.ToString(CultureInfo.InvariantCulture)}({move.Die.ToString(CultureInfo.InvariantCulture)})";
        }

        if (move.IsBearOff)
        {
            return $"{move.From.Number.ToString(CultureInfo.InvariantCulture)}/off({move.Die.ToString(CultureInfo.InvariantCulture)})";
        }

        return $"{move.From.Number.ToString(CultureInfo.InvariantCulture)}/{move.To.Number.ToString(CultureInfo.InvariantCulture)}({move.Die.ToString(CultureInfo.InvariantCulture)})";
    }
}
