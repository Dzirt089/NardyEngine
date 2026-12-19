using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using Microsoft.Extensions.Logging.Abstractions;
using Nardy.App.Services.Updates;

namespace Nardy.App.Tests;

public sealed class UpdateDownloaderTests
{
    private static readonly byte[] Payload = "nardy-update-payload"u8.ToArray();

    private static string TempDir()
    {
        var path = Path.Combine(Path.GetTempPath(), "nardy-update-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static string Hash(byte[] data) => Convert.ToHexString(SHA256.HashData(data));

    private static UpdateAsset Asset(byte[]? payload = null, long? size = null, string? hash = null)
    {
        var data = payload ?? Payload;
        return new UpdateAsset("setup.exe", "https://example.test/setup.exe", hash ?? Hash(data), size ?? data.Length);
    }

    private static UpdateDownloader Downloader(byte[] payload, HttpStatusCode code = HttpStatusCode.OK) =>
        new(new HttpClient(new ByteHandler(code, payload)), NullLogger<UpdateDownloader>.Instance);

    [Fact]
    public async Task Успешная_загрузка_пишет_файл_и_удаляет_part()
    {
        var dir = TempDir();
        try
        {
            var result = await Downloader(Payload).DownloadAsync(Asset(), dir);

            Assert.True(result.IsSuccess);
            Assert.Equal(Payload, await File.ReadAllBytesAsync(result.Value));
            Assert.False(File.Exists(result.Value + ".part"));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public async Task Несовпадение_sha256_даёт_отказ_и_не_оставляет_файл()
    {
        var dir = TempDir();
        try
        {
            var result = await Downloader(Payload).DownloadAsync(Asset(hash: new string('0', 64)), dir);

            Assert.True(result.IsFailure);
            Assert.Empty(Directory.GetFiles(dir));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public async Task Несовпадение_размера_даёт_отказ()
    {
        var dir = TempDir();
        try
        {
            var result = await Downloader(Payload).DownloadAsync(Asset(size: 1, hash: Hash(Payload)), dir);

            Assert.True(result.IsFailure);
            Assert.Empty(Directory.GetFiles(dir));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public async Task Ошибка_http_даёт_отказ()
    {
        var dir = TempDir();
        try
        {
            var result = await Downloader(Payload, HttpStatusCode.Forbidden).DownloadAsync(Asset(), dir);

            Assert.Contains("403", result.Error);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public async Task Сообщает_о_прогрессе_загрузки()
    {
        var dir = TempDir();
        try
        {
            var progress = new RecordingProgress();
            await Downloader(Payload).DownloadAsync(Asset(), dir, progress);

            Assert.NotEmpty(progress.Values);
            Assert.Equal(Payload.Length, progress.Values[^1].BytesReceived);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    private sealed class RecordingProgress : IProgress<UpdateDownloadProgress>
    {
        public List<UpdateDownloadProgress> Values { get; } = new();

        public void Report(UpdateDownloadProgress value) => Values.Add(value);
    }

    private sealed class ByteHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _code;
        private readonly byte[] _data;

        public ByteHandler(HttpStatusCode code, byte[] data)
        {
            _code = code;
            _data = data;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var content = new ByteArrayContent(_data);
            content.Headers.ContentLength = _data.Length;
            return Task.FromResult(new HttpResponseMessage(_code) { Content = content });
        }
    }
}
