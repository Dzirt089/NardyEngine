using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace Nardy.AI.Onnx;

/// <summary>
/// Оценщик позиции на нейросетях wildbg (docs/superpowers/specs/06-wildbg-contract.md). Вход кодирует
/// <see cref="WildbgPositionEncoder"/>, выход — шесть вероятностей после Softmax с точки зрения ходящего:
/// win_normal, win_gammon, win_bg, lose_normal, lose_gammon, lose_bg. В коротких нардах проекта гаммоны не считаются,
/// поэтому берётся вероятность выиграть партию (сумма первых трёх), а оценка игрока — её дополнение до единицы.
/// Отсутствие или порча файлов модели — ожидаемый отказ <see cref="Result{T}"/> (backend.md §3).
/// </summary>
public sealed class WildbgOnnxEvaluator : IPositionEvaluator, IDisposable
{
    private const int OutputSize = 6;
    private const int WinOutputCount = 3;

    private Loaded? _contact;
    private Loaded? _race;

    /// <inheritdoc />
    public bool IsReady => _contact is not null;

    /// <summary>Загружена ли отдельная сеть для гонки (иначе единая сеть v0008 считает все позиции).</summary>
    public bool HasRaceNetwork => _race is not null;

    /// <summary>Есть ли в каталоге файлы моделей wildbg: пара contact и race либо единая сеть.</summary>
    /// <param name="modelsDirectory">Каталог models/.</param>
    /// <returns><see langword="true"/>, если найден хотя бы один из допустимых наборов файлов.</returns>
    public static bool HasModelFiles(string modelsDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modelsDirectory);
        return File.Exists(Path.Combine(modelsDirectory, ModelProfile.ShortWildbg.FileName))
            || (File.Exists(Path.Combine(modelsDirectory, ModelProfile.ShortWildbgContact.FileName))
                && File.Exists(Path.Combine(modelsDirectory, ModelProfile.ShortWildbgRace.FileName)));
    }

    /// <summary>
    /// Загружает модели из каталога: пара contact + race, если есть обе, иначе единая сеть v0008.
    /// Прежние модели заменяются только при успехе.
    /// </summary>
    /// <param name="modelsDirectory">Каталог models/.</param>
    /// <returns>Успех или причина отказа.</returns>
    public Result<Unit> LoadFromDirectory(string modelsDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modelsDirectory);
        var contact = Path.Combine(modelsDirectory, ModelProfile.ShortWildbgContact.FileName);
        var race = Path.Combine(modelsDirectory, ModelProfile.ShortWildbgRace.FileName);
        if (File.Exists(contact) && File.Exists(race))
        {
            return LoadModels(contact, race);
        }

        return LoadModels(Path.Combine(modelsDirectory, ModelProfile.ShortWildbg.FileName));
    }

    /// <summary>Загружает сеть контактных позиций и, если задана, сеть гонки.</summary>
    /// <param name="contactPath">Путь к сети на 202 входа (или единой сети v0008).</param>
    /// <param name="racePath">Путь к сети гонки на 186 входов; без него все позиции считает первая сеть.</param>
    /// <returns>Успех или причина отказа.</returns>
    public Result<Unit> LoadModels(string contactPath, string? racePath = null)
    {
        if (string.IsNullOrWhiteSpace(contactPath))
        {
            return Result<Unit>.Fail("Путь к файлу модели не задан.");
        }

        var contact = ReadFile(contactPath);
        if (contact.IsFailure)
        {
            return Result<Unit>.Fail(contact.Error);
        }

        byte[]? raceBytes = null;
        if (racePath is not null)
        {
            var race = ReadFile(racePath);
            if (race.IsFailure)
            {
                return Result<Unit>.Fail(race.Error);
            }

            raceBytes = race.Value;
        }

        return LoadModels(contact.Value, raceBytes);
    }

    /// <summary>Загружает модели из байтов: сеть contact и, если задана, сеть гонки.</summary>
    /// <param name="contactModel">Байты сети на 202 входа (или единой сети v0008).</param>
    /// <param name="raceModel">Байты сети гонки на 186 входов; без неё все позиции считает первая сеть.</param>
    /// <returns>Успех или причина отказа.</returns>
    public Result<Unit> LoadModels(byte[] contactModel, byte[]? raceModel = null)
    {
        ArgumentNullException.ThrowIfNull(contactModel);
        var contact = Open(contactModel, WildbgPositionEncoder.ContactInputSize);
        if (contact.IsFailure)
        {
            return Result<Unit>.Fail(contact.Error);
        }

        Loaded? race = null;
        if (raceModel is not null)
        {
            var opened = Open(raceModel, WildbgPositionEncoder.RaceInputSize);
            if (opened.IsFailure)
            {
                contact.Value.Session.Dispose();
                return Result<Unit>.Fail(opened.Error);
            }

            race = opened.Value;
        }

        var previousContact = _contact;
        var previousRace = _race;
        _contact = contact.Value;
        _race = race;
        previousContact?.Session.Dispose();
        previousRace?.Session.Dispose();
        return Result<Unit>.Ok(Unit.Value);
    }

    private static Result<byte[]> ReadFile(string path)
    {
        if (!File.Exists(path))
        {
            return Result<byte[]>.Fail($"Файл модели не найден: {path}");
        }

        try
        {
            return Result<byte[]>.Ok(File.ReadAllBytes(path));
        }
        catch (IOException exception)
        {
            return Result<byte[]>.Fail($"Не удалось прочитать файл модели: {exception.Message}");
        }
        catch (UnauthorizedAccessException exception)
        {
            return Result<byte[]>.Fail($"Нет доступа к файлу модели: {exception.Message}");
        }
    }

    /// <summary>
    /// Оценивает позицию: вероятность победы игрока, при условии что очередь хода у соперника (позиция после хода игрока).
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

        var contact = _contact ?? throw new DomainException("Модель не загружена: вызовите LoadModels или LoadFromDirectory.");
        var mover = player.Opponent();
        var useRace = _race is not null && WildbgPositionEncoder.IsRace(board, mover);
        var network = useRace ? _race! : contact;
        var input = useRace ? WildbgPositionEncoder.EncodeRace(board, mover) : WildbgPositionEncoder.EncodeContact(board, mover);
        var tensor = new DenseTensor<float>(input, new[] { 1, input.Length });
        using var results = network.Session.Run(new[] { NamedOnnxValue.CreateFromTensor(network.InputName, tensor) });
        var output = results[0].AsTensor<float>();

        var moverWins = 0f;
        for (var index = 0; index < OutputSize; index++)
        {
            if (float.IsNaN(output[0, index]))
            {
                throw new DomainException("Модель вернула не число (NaN).");
            }

            if (index < WinOutputCount)
            {
                moverWins += output[0, index];
            }
        }

        return Math.Clamp(1f - moverWins, 0f, 1f);
    }

    /// <summary>Освобождает сессии ONNX Runtime.</summary>
    public void Dispose()
    {
        _contact?.Session.Dispose();
        _race?.Session.Dispose();
        _contact = null;
        _race = null;
    }

    private static Result<Loaded> Open(byte[] model, int inputSize)
    {
        if (model.Length == 0)
        {
            return Result<Loaded>.Fail("Файл модели пуст.");
        }

        InferenceSession session;
        try
        {
            session = new InferenceSession(model);
        }
        catch (OnnxRuntimeException exception)
        {
            return Result<Loaded>.Fail($"Файл не является корректной моделью ONNX: {exception.Message}");
        }
        catch (IOException exception)
        {
            return Result<Loaded>.Fail($"Не удалось прочитать файл модели: {exception.Message}");
        }
        catch (UnauthorizedAccessException exception)
        {
            return Result<Loaded>.Fail($"Нет доступа к файлу модели: {exception.Message}");
        }

        var check = ValidateContract(session, inputSize);
        if (check.IsFailure)
        {
            session.Dispose();
            return Result<Loaded>.Fail(check.Error);
        }

        return Result<Loaded>.Ok(new Loaded(session, check.Value));
    }

    private static Result<string> ValidateContract(InferenceSession session, int inputSize)
    {
        if (session.InputMetadata.Count != 1 || session.OutputMetadata.Count != 1)
        {
            return Result<string>.Fail("Модель должна иметь ровно один вход и один выход.");
        }

        var input = session.InputMetadata.First();
        if (input.Value.ElementType != typeof(float) || !HasShape(input.Value.Dimensions, inputSize))
        {
            return Result<string>.Fail($"Вход модели должен быть float [N, {inputSize}].");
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

    private sealed record Loaded(InferenceSession Session, string InputName);
}
