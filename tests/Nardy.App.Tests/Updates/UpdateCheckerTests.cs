using System.Net;
using System.Net.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Nardy.App.Services.Updates;

namespace Nardy.App.Tests;

public sealed class UpdateCheckerTests
{
    private const string Url = "https://example.test/update.json";
    private const string Hash = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    private static UpdateChecker Checker(StubHandler handler, string current = "0.2-preview.9") =>
        new(new HttpClient(handler), Url, current, NullLogger<UpdateChecker>.Instance);

    [Theory]
    [InlineData("0.2-preview.9", true)]
    [InlineData("0.2-preview.10", false)]
    [InlineData("0.2-preview.11", false)]
    [InlineData("0.3", false)]
    public async Task Сравнивает_версии_и_выставляет_признак_новой(string current, bool expected)
    {
        var handler = new StubHandler(_ => Json(HttpStatusCode.OK, "0.2-preview.10"));

        var result = await Checker(handler, current).CheckAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal(expected, result.Value.IsNewer);
    }

    [Fact]
    public async Task Код_ошибки_сервера_даёт_отказ()
    {
        var result = await Checker(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound))).CheckAsync();

        Assert.True(result.IsFailure);
        Assert.Contains("404", result.Error);
    }

    [Fact]
    public async Task Сетевая_ошибка_даёт_русский_отказ()
    {
        var result = await Checker(new StubHandler(_ => throw new HttpRequestException("нет сети"))).CheckAsync();

        Assert.True(result.IsFailure);
        Assert.Contains("сервером обновлений", result.Error);
    }

    [Fact]
    public async Task Таймаут_отличается_от_отмены_пользователем()
    {
        var result = await Checker(new StubHandler(_ => throw new TaskCanceledException())).CheckAsync();

        Assert.Contains("не ответил вовремя", result.Error);
    }

    [Fact]
    public async Task Отмена_пользователя_даёт_отдельный_текст()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var result = await Checker(new StubHandler(_ => throw new OperationCanceledException())).CheckAsync(cts.Token);

        Assert.Contains("отменена", result.Error);
    }

    private static HttpResponseMessage Json(HttpStatusCode code, string version)
    {
        var body = "{\"version\":\"" + version + "\",\"tag\":\"v" + version + "\",\"assets\":{\"win-x64\":{\"name\":\"setup.exe\",\"url\":\"https://example.test/setup.exe\",\"sha256\":\"" + Hash + "\",\"size\":10}}}";
        return new HttpResponseMessage(code) { Content = new StringContent(body) };
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _respond;

        public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) => _respond = respond;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(_respond(request));
    }
}
