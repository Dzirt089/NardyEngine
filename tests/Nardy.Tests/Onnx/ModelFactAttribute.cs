namespace Nardy.Tests;

/// <summary>
/// Тест, требующий настоящий файл models/short.onnx. Если файла нет (например, в CI), тест пропускается,
/// а не падает.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class ModelFactAttribute : FactAttribute
{
    /// <summary>Имя файла модели коротких нард.</summary>
    public const string ShortModelFile = "short.onnx";

    /// <summary>Создаёт атрибут и пропускает тест, если модели нет.</summary>
    public ModelFactAttribute()
    {
        if (FindModel(ShortModelFile) is null)
        {
            Skip = "Файл models/short.onnx не найден: обученной модели в репозитории пока нет.";
        }
    }

    /// <summary>Ищет файл в models/ рядом с исполняемым файлом, затем в корне репозитория.</summary>
    /// <param name="fileName">Имя файла.</param>
    /// <returns>Полный путь или <see langword="null"/>.</returns>
    public static string? FindModel(string fileName)
    {
        var beside = Path.Combine(AppContext.BaseDirectory, "models", fileName);
        if (File.Exists(beside))
        {
            return beside;
        }

        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "NardyEngine.sln")))
            {
                var inRepo = Path.Combine(dir.FullName, "models", fileName);
                return File.Exists(inRepo) ? inRepo : null;
            }
        }

        return null;
    }
}
