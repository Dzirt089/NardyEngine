namespace Nardy.Tests;

public sealed class ModelProfileTests
{
    [Fact]
    public void Короткие_нарды_используют_файл_short_onnx()
    {
        Assert.Equal("short.onnx", ModelProfile.ForVariant(NardyVariant.Short).FileName);
    }

    [Fact]
    public void Длинные_нарды_используют_файл_long_onnx()
    {
        Assert.Equal("long.onnx", ModelProfile.ForVariant(NardyVariant.Long).FileName);
    }

    [Fact]
    public void Профиль_без_варианта_запрещён()
    {
        Assert.Throws<ArgumentNullException>(() => ModelProfile.ForVariant(null!));
    }

    [Fact]
    public void Загрузка_по_варианту_из_пустого_каталога_даёт_отказ_без_исключения()
    {
        using var evaluator = new OnnxEvaluator();
        var result = evaluator.LoadModelForVariant(NardyVariant.Short, Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
        Assert.True(result.IsFailure);
    }

    [Fact]
    public void Загрузка_по_варианту_берёт_имя_файла_из_профиля()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            File.Copy(Fixtures.Linear, Path.Combine(directory, "short.onnx"));
            using var evaluator = new OnnxEvaluator();
            Assert.True(evaluator.LoadModelForVariant(NardyVariant.Short, directory).IsSuccess);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
