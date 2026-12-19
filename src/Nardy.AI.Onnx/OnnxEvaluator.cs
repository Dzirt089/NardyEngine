using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace Nardy.AI.Onnx;

/// <summary>
/// Оценщик позиции на нейросети ONNX: вход — 198 признаков (<see cref="PositionEncoder"/>), выход — вероятность
/// победы ходящего (контракт: docs/superpowers/specs/03-onnx-contract.md). Отсутствие или порча файла модели —
/// ожидаемый отказ <see cref="Result{T}"/>, а не исключение (backend.md §3).
/// </summary>
public sealed class OnnxEvaluator : IPositionEvaluator, IDisposable
{
    private const int OutputSize = 1;

    private readonly NardyVariant _variant;
    private InferenceSession? _session;
    private string _inputName = string.Empty;

    /// <summary>Создаёт оценщик коротких нард (кодировщик <see cref="PositionEncoder"/>).</summary>
    public OnnxEvaluator()
        : this(NardyVariant.Short)
    {
    }

    /// <summary>Создаёт оценщик с кодировщиком выбранного варианта.</summary>
    /// <param name="variant">Вариант нард: короткие — <see cref="PositionEncoder"/>, длинные — <see cref="LongPositionEncoder"/>.</param>
    public OnnxEvaluator(NardyVariant variant)
    {
        ArgumentNullException.ThrowIfNull(variant);
        _variant = variant;
    }

    /// <inheritdoc />
    public bool IsReady => _session is not null;

    /// <summary>Загружает модель; прежняя модель (если была) заменяется только при успехе.</summary>
    /// <param name="path">Путь к файлу .onnx.</param>
    /// <returns>Успех или причина отказа.</returns>
    public Result<Unit> LoadModel(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return Result<Unit>.Fail("Путь к файлу модели не задан.");
        }

        if (!File.Exists(path))
        {
            return Result<Unit>.Fail($"Файл модели не найден: {path}");
        }

        byte[] model;
        try
        {
            model = File.ReadAllBytes(path);
        }
        catch (IOException exception)
        {
            return Result<Unit>.Fail($"Не удалось прочитать файл модели: {exception.Message}");
        }
        catch (UnauthorizedAccessException exception)
        {
            return Result<Unit>.Fail($"Нет доступа к файлу модели: {exception.Message}");
        }

        return LoadModel(model);
    }

    /// <summary>Загружает модель из байтов; прежняя модель (если была) заменяется только при успехе.</summary>
    /// <param name="model">Байты файла .onnx.</param>
    /// <returns>Успех или причина отказа.</returns>
    public Result<Unit> LoadModel(byte[] model)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (model.Length == 0)
        {
            return Result<Unit>.Fail("Файл модели пуст.");
        }

        InferenceSession session;
        try
        {
            session = new InferenceSession(model);
        }
        catch (OnnxRuntimeException exception)
        {
            return Result<Unit>.Fail($"Файл не является корректной моделью ONNX: {exception.Message}");
        }

        var check = ValidateContract(session);
        if (check.IsFailure)
        {
            session.Dispose();
            return Result<Unit>.Fail(check.Error);
        }

        var previous = _session;
        _inputName = check.Value;
        _session = session;
        previous?.Dispose();
        return Result<Unit>.Ok(Unit.Value);
    }

    /// <summary>Загружает модель варианта из каталога моделей по профилю <see cref="ModelProfile"/>.</summary>
    /// <param name="variant">Вариант игры.</param>
    /// <param name="modelsDirectory">Каталог models/.</param>
    /// <returns>Успех или причина отказа.</returns>
    public Result<Unit> LoadModelForVariant(NardyVariant variant, string modelsDirectory)
    {
        ArgumentNullException.ThrowIfNull(variant);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelsDirectory);
        return LoadModel(Path.Combine(modelsDirectory, ModelProfile.ForVariant(variant).FileName));
    }

    /// <summary>
    /// Оценивает позицию: вероятность победы игрока, при условии что очередь хода у соперника
    /// (позиция после хода игрока).
    /// </summary>
    /// <param name="board">Позиция.</param>
    /// <param name="player">Оцениваемый игрок.</param>
    /// <returns>Число в диапазоне [0, 1].</returns>
    /// <exception cref="DomainException">Модель не загружена или вернула не число.</exception>
    public float Evaluate(Board board, PlayerColor player)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(player);

        if (board.HomeCount(player) == Board.CheckersPerPlayer)
        {
            return 1f;
        }

        if (board.HomeCount(player.Opponent()) == Board.CheckersPerPlayer)
        {
            return 0f;
        }

        var session = _session ?? throw new DomainException("Модель не загружена: вызовите LoadModel.");
        var mover = player.Opponent();
        var input = ReferenceEquals(_variant, NardyVariant.Long)
            ? LongPositionEncoder.Encode(board, mover)
            : PositionEncoder.Encode(board, mover);
        var tensor = new DenseTensor<float>(input, new[] { 1, PositionEncoder.InputSize });
        using var results = session.Run(new[] { NamedOnnxValue.CreateFromTensor(_inputName, tensor) });
        var moverWins = results[0].AsTensor<float>()[0, 0];
        if (float.IsNaN(moverWins))
        {
            throw new DomainException("Модель вернула не число (NaN).");
        }

        return Math.Clamp(1f - moverWins, 0f, 1f);
    }

    /// <summary>Освобождает сессию ONNX Runtime.</summary>
    public void Dispose()
    {
        _session?.Dispose();
        _session = null;
    }

    private static Result<string> ValidateContract(InferenceSession session)
    {
        if (session.InputMetadata.Count != 1 || session.OutputMetadata.Count != 1)
        {
            return Result<string>.Fail("Модель должна иметь ровно один вход и один выход.");
        }

        var input = session.InputMetadata.First();
        if (input.Value.ElementType != typeof(float) || !HasShape(input.Value.Dimensions, PositionEncoder.InputSize))
        {
            return Result<string>.Fail($"Вход модели должен быть float [N, {PositionEncoder.InputSize}].");
        }

        var output = session.OutputMetadata.First();
        if (output.Value.ElementType != typeof(float) || !HasShape(output.Value.Dimensions, OutputSize))
        {
            return Result<string>.Fail($"Выход модели должен быть float [N, {OutputSize}].");
        }

        return Result<string>.Ok(input.Key);
    }

    private static bool HasShape(int[] dimensions, int width) =>
        dimensions.Length == 2 && dimensions[1] == width;
}
