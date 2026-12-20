using Nardy.App.Services.Updates;

namespace Nardy.App.Tests;

public sealed class SemanticVersionTests
{
    [Theory]
    [InlineData("0.2-preview.10", "0.2-preview.9")]
    [InlineData("0.2-preview.9", "0.2-preview")]
    [InlineData("0.3", "0.2-preview.99")]
    [InlineData("0.2.1", "0.2")]
    [InlineData("0.2", "0.2-preview")]
    [InlineData("0.2.0", "0.2-preview.99")]
    public void Более_новая_версия_больше(string leftText, string rightText)
    {
        var left = AppSemanticVersion.Parse(leftText).Value;
        var right = AppSemanticVersion.Parse(rightText).Value;

        Assert.True(left > right);
    }

    [Fact]
    public void Метаданные_сборки_не_влияют_на_сравнение()
    {
        var withMeta = AppSemanticVersion.Parse("v0.2-preview.10+abcdef").Value;
        var plain = AppSemanticVersion.Parse("0.2-preview.10").Value;

        Assert.Equal(plain, withMeta);
    }

    [Theory]
    [InlineData("")]
    [InlineData("preview")]
    [InlineData("1.2.3.4")]
    [InlineData("0.2-")]
    public void Некорректная_строка_отклоняется(string text)
    {
        Assert.True(AppSemanticVersion.Parse(text).IsFailure);
    }
}
