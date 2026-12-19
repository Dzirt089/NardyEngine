using System.Globalization;

namespace Nardy.App.Controls;

/// <summary>Измеритель fps для отладочной сборки (спека 22, §6): среднее по окну последних 60 кадров.</summary>
public sealed class FrameMeter
{
    /// <summary>Размер окна кадров для среднего.</summary>
    public const int WindowFrames = 60;

    private readonly double[] _frames = new double[WindowFrames];
    private int _count;
    private int _next;

    /// <summary>Кадров в секунду по окну; 0, пока кадров меньше двух.</summary>
    public double Fps { get; private set; }

    /// <summary>Сколько кадров накоплено (не больше размера окна).</summary>
    public int Frames => _count;

    /// <summary>Текст для наложения на доску: «60 fps»; пусто, пока кадров мало.</summary>
    public string Text => Fps > 0 ? string.Create(CultureInfo.InvariantCulture, $"{Fps:0} fps") : string.Empty;

    /// <summary>Добавляет кадр.</summary>
    /// <param name="seconds">Время кадра в секундах от начала отсчёта.</param>
    public void Record(double seconds)
    {
        _frames[_next] = seconds;
        _next = (_next + 1) % WindowFrames;
        if (_count < WindowFrames)
        {
            _count++;
        }

        Fps = Compute();
    }

    /// <summary>Сбрасывает накопленные кадры.</summary>
    public void Reset()
    {
        _count = 0;
        _next = 0;
        Fps = 0;
    }

    private double Compute()
    {
        if (_count < 2)
        {
            return 0;
        }

        var newest = _frames[(_next - 1 + WindowFrames) % WindowFrames];
        var oldestIndex = _count == WindowFrames ? _next : 0;
        var elapsed = newest - _frames[oldestIndex];
        return elapsed > 0 ? (_count - 1) / elapsed : 0;
    }
}
