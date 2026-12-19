using Nardy.App.Services.Updates;

namespace Nardy.App.Tests;

public sealed class UpdateManifestTests
{
    private const string ValidHash = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    private static string Manifest(string name = "NardyEngine-Setup-v0.2-preview.10.exe", string url = "https://github.com/Dzirt089/NardyEngine/releases/download/v1/file.exe", string hash = ValidHash)
    {
        return $$"""
        {
          "version": "0.2-preview.10",
          "tag": "v0.2-preview.10",
          "publishedAt": "2026-12-19T20:00:00Z",
          "commit": "abc",
          "assets": {
            "win-x64": { "name": "{{name}}", "url": "{{url}}", "sha256": "{{hash}}", "size": 123 }
          }
        }
        """;
    }

    [Fact]
    public void Корректный_манифест_читается()
    {
        var manifest = UpdateManifestParser.Parse(Manifest());

        Assert.True(manifest.IsSuccess);
        Assert.Equal("0.2-preview.10", manifest.Value.Version.ToString());
        Assert.Equal(123, manifest.Value.Assets["win-x64"].Size);
    }

    [Theory]
    [InlineData("..\\evil.exe")]
    [InlineData("../evil.exe")]
    [InlineData("")]
    public void Имя_файла_с_путём_отклоняется(string name)
    {
        Assert.True(UpdateManifestParser.Parse(Manifest(name: name)).IsFailure);
    }

    [Fact]
    public void Не_https_ссылка_отклоняется()
    {
        Assert.True(UpdateManifestParser.Parse(Manifest(url: "file:///c:/update.exe")).IsFailure);
    }

    [Fact]
    public void Неверная_контрольная_сумма_отклоняется()
    {
        Assert.True(UpdateManifestParser.Parse(Manifest(hash: "xyz")).IsFailure);
    }

    [Fact]
    public void Пустой_манифест_отклоняется()
    {
        Assert.True(UpdateManifestParser.Parse("").IsFailure);
    }
}
