using System.Net;
using System.Net.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Nardy.App.Services.Updates;

namespace Nardy.App.Tests;

public sealed class UpdateServiceTests
{
    private const string Hash = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    private static UpdateService Service(StubInstaller installer, HttpMessageHandler handler, string dir)
    {
        var http = new HttpClient(handler);
        var checker = new UpdateChecker(http, "https://example.test/update.json", "0.2-preview.9", NullLogger<UpdateChecker>.Instance);
        var downloader = new UpdateDownloader(http, NullLogger<UpdateDownloader>.Instance);
        return new UpdateService(checker, downloader, installer, dir, NullLogger<UpdateService>.Instance);
    }

    [Fact]
    public async Task Проверка_возвращает_результат_проверяющего()
    {
        var handler = new StubHandler();
        var service = Service(new StubInstaller(), handler, Path.GetTempPath());

        var result = await service.CheckAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal("win-x64", service.PlatformKey);
    }

    [Fact]
    public async Task Установка_несуществующего_файла_отклоняется()
    {
        var service = Service(new StubInstaller(), new StubHandler(), Path.GetTempPath());

        var result = await service.InstallAsync(Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".exe"));

        Assert.True(result.IsFailure);
        Assert.Contains("не найден", result.Error);
    }

    [Fact]
    public async Task Установка_передаёт_файл_платформенному_установщику()
    {
        var dir = Path.Combine(Path.GetTempPath(), "nardy-service-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var file = Path.Combine(dir, "setup.exe");
            await File.WriteAllTextAsync(file, "x");
            var installer = new StubInstaller();

            var result = await Service(installer, new StubHandler(), dir).InstallAsync(file);

            Assert.True(result.IsSuccess);
            Assert.Equal(file, installer.InstalledPath);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public async Task Отказ_установщика_пробрасывается_с_текстом()
    {
        var dir = Path.Combine(Path.GetTempPath(), "nardy-service-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var file = Path.Combine(dir, "setup.exe");
            await File.WriteAllTextAsync(file, "x");

            var result = await Service(new StubInstaller { Fail = "Нет прав." }, new StubHandler(), dir).InstallAsync(file);

            Assert.Equal("Нет прав.", result.Error);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    private sealed class StubInstaller : IUpdateInstaller
    {
        public string? Fail { get; init; }

        public string? InstalledPath { get; private set; }

        public string PlatformKey => "win-x64";

        public Task<Result> InstallAsync(string filePath, CancellationToken cancellationToken = default)
        {
            InstalledPath = filePath;
            return Task.FromResult(Fail is null ? Result.Ok() : Result.Fail(Fail));
        }
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = "{\"version\":\"0.2-preview.10\",\"assets\":{\"win-x64\":{\"name\":\"setup.exe\",\"url\":\"https://example.test/setup.exe\",\"sha256\":\"" + Hash + "\",\"size\":1}}}";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) });
        }
    }
}
