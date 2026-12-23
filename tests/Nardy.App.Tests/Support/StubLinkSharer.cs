using Nardy.App.Services;

namespace Nardy.App.Tests.Support;

/// <summary>Управляемая заглушка передачи ссылки на релиз.</summary>
internal sealed class StubLinkSharer : ILinkSharer
{
    public string? LastTitle { get; private set; }

    public string? LastUrl { get; private set; }

    public int ShareCalls { get; private set; }

    public Result NextResult { get; set; } = Result.Ok();

    public Task<Result> ShareAsync(string title, string url, CancellationToken cancellationToken = default)
    {
        ShareCalls++;
        LastTitle = title;
        LastUrl = url;
        return Task.FromResult(NextResult);
    }
}
